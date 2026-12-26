using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Microsoft.Extensions.Logging;

namespace Hydra.Ai.Api.Services
{
    public class LlmClient : ILlmClient
    {
        private readonly HttpClient _httpClient;
        private readonly IAiSettingService _aiSettingService;
        private readonly ILogger<LlmClient> _logger;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public LlmClient(HttpClient httpClient, IAiSettingService aiSettingService, ILogger<LlmClient> logger)
        {
            _httpClient = httpClient;
            _aiSettingService = aiSettingService;
            _logger = logger;
        }

        public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default)
        {
            var settings = _aiSettingService.GetCurrentSettings();

            if (!settings.IsEnabled)
            {
                _logger.LogWarning("AI features are disabled in configuration.");
                return string.Empty;
            }

            var provider = (settings.Provider ?? string.Empty).Trim().ToLowerInvariant();

            // Mock provider for offline testing / development
            if (provider == "mock" || (string.IsNullOrWhiteSpace(settings.ApiKey) && provider != "ollama"))
            {
                _logger.LogInformation("Using mock LLM response (no API key configured or provider=mock).");
                return GetMockResponse(userPrompt);
            }

            try
            {
                var timeoutSeconds = settings.TimeoutSeconds > 0 ? settings.TimeoutSeconds : 30;
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

                if (provider == "anthropic")
                {
                    return await CallAnthropicAsync(settings, systemPrompt, userPrompt, timeoutCts.Token);
                }

                // Default: OpenAI-compatible (OpenAI, Ollama, Groq, DeepSeek, etc.)
                return await CallOpenAiCompatibleAsync(settings, systemPrompt, userPrompt, timeoutCts.Token);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to call LLM provider {Provider}", settings.Provider);
                return string.Empty;
            }
        }

        public async Task<T?> CompleteJsonAsync<T>(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default) where T : class
        {
            var raw = await CompleteAsync(systemPrompt, userPrompt, cancellationToken);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            return ExtractJson<T>(raw);
        }

        private async Task<string> CallOpenAiCompatibleAsync(AiSettings settings, string systemPrompt, string userPrompt, CancellationToken cancellationToken)
        {
            var baseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl)
                ? "https://api.openai.com/v1"
                : settings.BaseUrl.TrimEnd('/');

            var endpoint = baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/chat/completions";

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);

            if (!string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            }

            var payload = new
            {
                model = string.IsNullOrWhiteSpace(settings.Model) ? "gpt-4o-mini" : settings.Model,
                temperature = settings.Temperature,
                max_tokens = settings.MaxTokens,
                stream = false,
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                }
            };

            request.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("OpenAI-compatible API error {StatusCode} from {Endpoint}: {ResponseBody}", response.StatusCode, endpoint, responseBody);
                return string.Empty;
            }

            return ExtractCompletionText(responseBody);
        }

        private async Task<string> CallAnthropicAsync(AiSettings settings, string systemPrompt, string userPrompt, CancellationToken cancellationToken)
        {
            var baseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl)
                ? "https://api.anthropic.com/v1"
                : settings.BaseUrl.TrimEnd('/');

            var endpoint = baseUrl.EndsWith("/messages", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/messages";

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);

            if (!string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                request.Headers.Add("x-api-key", settings.ApiKey);
            }
            request.Headers.Add("anthropic-version", "2023-06-01");

            var payload = new
            {
                model = string.IsNullOrWhiteSpace(settings.Model) ? "claude-3-5-haiku-20241022" : settings.Model,
                max_tokens = settings.MaxTokens,
                temperature = settings.Temperature,
                stream = false,
                system = systemPrompt,
                messages = new object[]
                {
                    new { role = "user", content = userPrompt }
                }
            };

            request.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Anthropic API error {StatusCode} from {Endpoint}: {ResponseBody}", response.StatusCode, endpoint, responseBody);
                return string.Empty;
            }

            return ExtractCompletionText(responseBody);
        }

        private string ExtractCompletionText(string responseBody)
        {
            var trimmed = (responseBody ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return string.Empty;
            }

            // Handle Server-Sent Events (SSE) streams from gateways/proxies that force streaming
            if (trimmed.StartsWith("event:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Contains("\ndata:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Contains("\nevent:", StringComparison.OrdinalIgnoreCase))
            {
                var sseText = ParseSseStream(responseBody);
                if (!string.IsNullOrWhiteSpace(sseText))
                {
                    return sseText;
                }
            }

            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                var root = doc.RootElement;

                // OpenAI JSON format: choices[0].message.content
                if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    var firstChoice = choices[0];
                    if (firstChoice.TryGetProperty("message", out var message) &&
                        message.TryGetProperty("content", out var content) &&
                        content.ValueKind == JsonValueKind.String)
                    {
                        return content.GetString() ?? string.Empty;
                    }
                }

                // Anthropic JSON format: content[].text (ignoring thinking blocks)
                if (root.TryGetProperty("content", out var contentArray) && contentArray.ValueKind == JsonValueKind.Array)
                {
                    var sb = new StringBuilder();
                    foreach (var item in contentArray.EnumerateArray())
                    {
                        if (item.TryGetProperty("type", out var type) &&
                            type.GetString() == "text" &&
                            item.TryGetProperty("text", out var text) &&
                            text.ValueKind == JsonValueKind.String)
                        {
                            sb.Append(text.GetString());
                        }
                    }
                    if (sb.Length > 0)
                    {
                        return sb.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse LLM JSON response.");
            }

            return string.Empty;
        }

        private static string ParseSseStream(string sseBody)
        {
            var sb = new StringBuilder();
            var lines = sseBody.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (!line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var jsonPart = line.Substring(5).Trim();
                if (string.IsNullOrWhiteSpace(jsonPart) || jsonPart == "[DONE]")
                {
                    continue;
                }

                try
                {
                    using var chunkDoc = JsonDocument.Parse(jsonPart);
                    var root = chunkDoc.RootElement;

                    // 1. OpenAI SSE chunk format: choices[0].delta.content (ignores reasoning_content)
                    if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                    {
                        var choice = choices[0];
                        if (choice.TryGetProperty("delta", out var delta) &&
                            delta.TryGetProperty("content", out var contentProp) &&
                            contentProp.ValueKind == JsonValueKind.String)
                        {
                            sb.Append(contentProp.GetString());
                        }
                        else if (choice.TryGetProperty("message", out var msg) &&
                                 msg.TryGetProperty("content", out var msgContent) &&
                                 msgContent.ValueKind == JsonValueKind.String)
                        {
                            sb.Append(msgContent.GetString());
                        }
                        continue;
                    }

                    // 2. Anthropic SSE chunk format: content_block_delta -> delta.text (ignores thinking_delta)
                    if (root.TryGetProperty("type", out var eventType))
                    {
                        var typeStr = eventType.GetString();
                        if (typeStr == "content_block_delta" && root.TryGetProperty("delta", out var delta))
                        {
                            var deltaType = delta.TryGetProperty("type", out var dt) ? dt.GetString() : null;
                            if (deltaType != "thinking_delta" &&
                                delta.TryGetProperty("text", out var textProp) &&
                                textProp.ValueKind == JsonValueKind.String)
                            {
                                sb.Append(textProp.GetString());
                            }
                        }
                        else if (typeStr == "content_block_start" &&
                                 root.TryGetProperty("content_block", out var cb) &&
                                 cb.TryGetProperty("type", out var cbType) &&
                                 cbType.GetString() == "text" &&
                                 cb.TryGetProperty("text", out var cbText) &&
                                 cbText.ValueKind == JsonValueKind.String)
                        {
                            sb.Append(cbText.GetString());
                        }
                    }
                }
                catch
                {
                    // Skip malformed SSE chunks
                }
            }

            return sb.ToString();
        }

        private static T? ExtractJson<T>(string raw) where T : class
        {
            var trimmed = raw.Trim();

            // Strip Markdown code block if present (e.g. ```json ... ```)
            var match = Regex.Match(trimmed, @"```(?:json)?\s*([\s\S]*?)\s*```", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var inner = match.Groups[1].Value.Trim();
                try
                {
                    var parsed = JsonSerializer.Deserialize<T>(inner, JsonOptions);
                    if (parsed != null)
                    {
                        return parsed;
                    }
                }
                catch
                {
                    // Fall through to outermost brace extraction
                }
            }

            var firstBrace = trimmed.IndexOf('{');
            var lastBrace = trimmed.LastIndexOf('}');
            if (firstBrace >= 0 && lastBrace > firstBrace)
            {
                var jsonSub = trimmed.Substring(firstBrace, lastBrace - firstBrace + 1);
                try
                {
                    return JsonSerializer.Deserialize<T>(jsonSub, JsonOptions);
                }
                catch
                {
                    return null;
                }
            }

            return null;
        }

        private static string GetMockResponse(string userPrompt)
        {
            // If the prompt is asking to extract product data
            if (userPrompt.Contains("Product data scraped") || userPrompt.Contains("candidateImageUrls"))
            {
                return JsonSerializer.Serialize(new
                {
                    name = "کاپشن جین کلاسیک فیت مناسب کلات‌شاپ (Classic Denim Jacket)",
                    slug = "clothshop-classic-denim-jacket",
                    sku = "CS-JKT-DENIM-001",
                    shortDescription = "کاپشن جین با فیت مناسب و پارچه دنیم بادوام، مناسب استایل روزمره و نیمه‌رسمی.",
                    fullDescriptionHtml = "<p>این کاپشن جین با پارچه دنیم باکیفیت و دوخت استاندارد، انتخابی بادوام برای استایل‌های روزمره و نیمه‌رسمی است.</p><h3>ویژگی‌های محصول</h3><ul><li>پارچه دنیم ضخیم و بادوام</li><li>فیت مناسب (Regular Fit)</li><li>دکمه‌های فلزی مقاوم</li></ul><h3>جنس و نگهداری</h3><ul><li>۹۸٪ پنبه، ۲٪ الاستان</li><li>شست‌وشو با آب سرد و خشک‌کردن در سایه</li></ul>",
                    metaTitle = "خرید کاپشن جین کلاسیک مردانه | کلات‌شاپ",
                    metaDescription = "کاپشن جین کلاسیک با فیت مناسب و پارچه بادوام برای استایل روزمره. خرید آنلاین با بهترین قیمت در کلات‌شاپ.",
                    metaKeywords = "کاپشن جین, دنیم مردانه, کاپشن کلاسیک, خرید کاپشن, کلات شاپ",
                    suggestedPrice = 1250000m,
                    brand = "ClothShop",
                    matchedCategoryNames = new[] { "مردانه", "کاپشن و Outerwear" },
                    safetyAdvisories = new[] { "فیت مناسب؛ برای اندام وسیع‌تر یک سایز بزرگ‌تر انتخاب کنید." },
                    imageUrls = new string[0]
                });
            }

            // Fallback for Gift Finder
            return JsonSerializer.Serialize(new
            {
                ageRangeKey = (string?)null,
                ageRangeLabel = (string?)null,
                growthAreas = new[] { "Casual", "Outdoor" },
                keywords = new[] { "jacket", "denim", "casual" },
                safetyAdvisories = new[] { "Runs true to size" },
                aiSummary = "Here are carefully selected pieces tailored to your criteria.",
                recommendedProductIds = new int[0]
            });
        }
    }
}
