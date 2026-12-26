using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Setting.Domain;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Microsoft.Extensions.Logging;

namespace Hydra.Ai.Api.Services
{
    public class AiSettingService : IAiSettingService
    {
        public const string SettingKey = "AiSettings";

        private readonly ISettingService _settingService;
        private readonly HttpClient _httpClient;
        private readonly ILogger<AiSettingService> _logger;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public AiSettingService(
            ISettingService settingService,
            HttpClient httpClient,
            ILogger<AiSettingService> logger)
        {
            _settingService = settingService;
            _httpClient = httpClient;
            _logger = logger;
        }

        public Task<AiSettings> GetCurrentSettingsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(GetCurrentSettings());
        }

        public AiSettings GetCurrentSettings()
        {
            try
            {
                var record = _settingService.GetByKey(SettingKey);
                if (record != null && !string.IsNullOrWhiteSpace(record.Value))
                {
                    var parsed = JsonSerializer.Deserialize<AiSettings>(record.Value, JsonOptions);
                    if (parsed != null)
                    {
                        return parsed;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load AiSettings from database.");
            }

            return new AiSettings();
        }

        public Task<Result<AiSettingsModel>> GetSettingsForDashboardAsync(CancellationToken cancellationToken = default)
        {
            var result = new Result<AiSettingsModel>();
            try
            {
                var current = GetCurrentSettings();
                result.Data = MapToDashboardModel(current);
                result.Status = ResultStatusEnum.Succeeded;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to prepare AiSettings for dashboard.");
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
            }

            return Task.FromResult(result);
        }

        public Task<Result<AiSettingsModel>> AddOrUpdateSettingsAsync(AiSettingsModel model, CancellationToken cancellationToken = default)
        {
            var result = new Result<AiSettingsModel>();
            try
            {
                var current = GetCurrentSettings();

                // Handle API key: if blank or masked with asterisks, keep current saved key
                var apiKey = model.ApiKey?.Trim();
                if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("***"))
                {
                    apiKey = current.ApiKey;
                }

                // Handle Image API key: if blank or masked with asterisks, keep current saved key
                var imageApiKey = model.ImageApiKey?.Trim();
                if (string.IsNullOrWhiteSpace(imageApiKey) || imageApiKey.Contains("***"))
                {
                    imageApiKey = current.ImageApiKey;
                }

                // Directly persist the input without arbitrary clamps or overrides
                var entity = new AiSettings
                {
                    IsEnabled = model.IsEnabled,
                    Provider = model.Provider ?? string.Empty,
                    ApiKey = apiKey,
                    BaseUrl = string.IsNullOrWhiteSpace(model.BaseUrl) ? null : model.BaseUrl.Trim(),
                    Model = model.Model ?? string.Empty,
                    Temperature = model.Temperature,
                    MaxTokens = model.MaxTokens,
                    TimeoutSeconds = model.TimeoutSeconds,
                    EnableResponseCache = model.EnableResponseCache,
                    CacheDurationMinutes = model.CacheDurationMinutes,
                    ImageProvider = string.IsNullOrWhiteSpace(model.ImageProvider) ? "Gemini" : model.ImageProvider.Trim(),
                    ImageApiKey = imageApiKey,
                    ImageBaseUrl = string.IsNullOrWhiteSpace(model.ImageBaseUrl) ? null : model.ImageBaseUrl.Trim(),
                    ImageModel = string.IsNullOrWhiteSpace(model.ImageModel) ? "gemini-2.5-flash-image" : model.ImageModel.Trim(),
                    ImageTimeoutSeconds = model.ImageTimeoutSeconds > 0 ? model.ImageTimeoutSeconds : 90
                };

                var serialized = JsonSerializer.Serialize(entity, JsonOptions);
                _settingService.AddOrUpdate(new SiteSetting
                {
                    Key = SettingKey,
                    Value = serialized,
                    ValueType = SettingValueTypeEnum.Json
                });

                _logger.LogInformation("AI settings updated in database. Provider: {Provider}, Model: {Model}", entity.Provider, entity.Model);

                result.Data = MapToDashboardModel(entity);
                result.Status = ResultStatusEnum.Succeeded;
                result.Message = "AI settings saved successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update AI settings.");
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
            }

            return Task.FromResult(result);
        }

        public async Task<Result<string>> TestConnectionAsync(TestAiConnectionRequest? request = null, CancellationToken cancellationToken = default)
        {
            var result = new Result<string>();
            try
            {
                var current = GetCurrentSettings();
                var isImageTarget = string.Equals(request?.Target?.Trim(), "image", StringComparison.OrdinalIgnoreCase);

                if (isImageTarget)
                {
                    return await TestImageConnectionInternalAsync(current, request, cancellationToken);
                }

                var provider = (request?.Provider ?? current.Provider ?? string.Empty).Trim().ToLowerInvariant();
                var apiKey = request?.ApiKey?.Trim();
                if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("***"))
                {
                    apiKey = current.ApiKey;
                }

                var baseUrl = request?.BaseUrl?.Trim() ?? current.BaseUrl;
                var model = !string.IsNullOrWhiteSpace(request?.Model) ? request.Model.Trim() : current.Model;
                var timeoutSeconds = request?.TimeoutSeconds > 0 ? request.TimeoutSeconds.Value : (current.TimeoutSeconds > 0 ? current.TimeoutSeconds : 30);

                if (provider == "mock")
                {
                    result.Status = ResultStatusEnum.Succeeded;
                    result.Data = "Mock provider is active. LLM simulation test passed successfully.";
                    return result;
                }

                if (string.IsNullOrWhiteSpace(apiKey) && provider != "ollama")
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = "API Key is required to test connection with provider: " + provider;
                    return result;
                }

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(Math.Min(timeoutSeconds, 45)));

                if (provider == "anthropic")
                {
                    var endpoint = string.IsNullOrWhiteSpace(baseUrl)
                        ? "https://api.anthropic.com/v1"
                        : baseUrl.TrimEnd('/');

                    if (!endpoint.EndsWith("/messages", StringComparison.OrdinalIgnoreCase))
                    {
                        endpoint += "/messages";
                    }

                    using var testRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
                    if (!string.IsNullOrWhiteSpace(apiKey))
                    {
                        testRequest.Headers.Add("x-api-key", apiKey);
                    }
                    testRequest.Headers.Add("anthropic-version", "2023-06-01");

                    var payload = new
                    {
                        model = string.IsNullOrWhiteSpace(model) ? "claude-3-5-haiku-20241022" : model,
                        max_tokens = 10,
                        messages = new object[]
                        {
                            new { role = "user", content = "ping" }
                        }
                    };

                    testRequest.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

                    var response = await _httpClient.SendAsync(testRequest, cts.Token);
                    var body = await response.Content.ReadAsStringAsync(cts.Token);

                    if (response.IsSuccessStatusCode)
                    {
                        result.Status = ResultStatusEnum.Succeeded;
                        result.Data = $"Connection successful! Provider returned HTTP {(int)response.StatusCode} OK.";
                        result.Message = "Connection verified successfully.";
                    }
                    else
                    {
                        result.Status = ResultStatusEnum.Failed;
                        result.Message = $"Anthropic API returned HTTP {(int)response.StatusCode}: {TruncateString(body, 300)}";
                    }

                    return result;
                }
                else
                {
                    // OpenAI-compatible (OpenAI, Ollama, 9router, Groq, DeepSeek, etc.)
                    var endpoint = string.IsNullOrWhiteSpace(baseUrl)
                        ? "https://api.openai.com/v1"
                        : baseUrl.TrimEnd('/');

                    if (!endpoint.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
                    {
                        endpoint += "/chat/completions";
                    }

                    using var testRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
                    if (!string.IsNullOrWhiteSpace(apiKey))
                    {
                        testRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                    }

                    var payload = new
                    {
                        model = string.IsNullOrWhiteSpace(model) ? "gpt-4o-mini" : model,
                        max_tokens = 10,
                        messages = new object[]
                        {
                            new { role = "user", content = "ping" }
                        }
                    };

                    testRequest.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

                    var response = await _httpClient.SendAsync(testRequest, cts.Token);
                    var body = await response.Content.ReadAsStringAsync(cts.Token);

                    if (response.IsSuccessStatusCode)
                    {
                        result.Status = ResultStatusEnum.Succeeded;
                        result.Data = $"Connection successful! Provider returned HTTP {(int)response.StatusCode} OK.";
                        result.Message = "Connection verified successfully.";
                    }
                    else
                    {
                        result.Status = ResultStatusEnum.Failed;
                        result.Message = $"Provider API returned HTTP {(int)response.StatusCode}: {TruncateString(body, 300)}";
                    }

                    return result;
                }
            }
            catch (OperationCanceledException)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = "Connection test timed out. Check the Base URL or network connectivity.";
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during LLM connection test.");
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = $"Connection failed: {ex.Message}";
                return result;
            }
        }

        private async Task<Result<string>> TestImageConnectionInternalAsync(
            AiSettings current,
            TestAiConnectionRequest? request,
            CancellationToken cancellationToken)
        {
            var result = new Result<string>();
            var provider = (request?.Provider ?? current.ImageProvider ?? "Gemini").Trim().ToLowerInvariant();

            var apiKey = request?.ApiKey?.Trim();
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("***"))
            {
                apiKey = !string.IsNullOrWhiteSpace(current.ImageApiKey) ? current.ImageApiKey : current.ApiKey;
            }

            var baseUrl = !string.IsNullOrWhiteSpace(request?.BaseUrl) ? request.BaseUrl.Trim() : current.ImageBaseUrl;
            var model = !string.IsNullOrWhiteSpace(request?.Model) ? request.Model.Trim() : current.ImageModel;
            var timeoutSeconds = request?.TimeoutSeconds > 0
                ? request.TimeoutSeconds.Value
                : (current.ImageTimeoutSeconds > 0 ? current.ImageTimeoutSeconds : 45);

            if (provider == "mock")
            {
                result.Status = ResultStatusEnum.Succeeded;
                result.Data = "Mock Image AI provider is active. Offline studio/lifestyle rendering simulation ready.";
                return result;
            }

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = $"Image AI API Key is required to test connection with provider: {provider}";
                return result;
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(Math.Min(timeoutSeconds, 45)));

            if (provider == "gemini")
            {
                var rootUrl = string.IsNullOrWhiteSpace(baseUrl)
                    ? "https://generativelanguage.googleapis.com/v1beta"
                    : baseUrl.TrimEnd('/');
                var cleanModel = (string.IsNullOrWhiteSpace(model) ? "gemini-2.5-flash-image" : model).TrimStart('/');
                if (cleanModel.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
                {
                    cleanModel = cleanModel["models/".Length..];
                }

                var endpoint = $"{rootUrl}/models/{cleanModel}";
                using var req = new HttpRequestMessage(HttpMethod.Get, endpoint);
                req.Headers.Add("x-goog-api-key", apiKey);

                var resp = await _httpClient.SendAsync(req, cts.Token);
                var body = await resp.Content.ReadAsStringAsync(cts.Token);

                if (resp.IsSuccessStatusCode)
                {
                    result.Status = ResultStatusEnum.Succeeded;
                    result.Data = $"Image AI connection successful! Verified Gemini model '{cleanModel}' (HTTP {(int)resp.StatusCode}).";
                    result.Message = "Image AI connection verified successfully.";
                }
                else
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = $"Gemini API returned HTTP {(int)resp.StatusCode}: {TruncateString(body, 300)}";
                }

                return result;
            }
            else
            {
                var rootUrl = string.IsNullOrWhiteSpace(baseUrl)
                    ? "https://api.openai.com/v1"
                    : baseUrl.TrimEnd('/');
                var endpoint = rootUrl.EndsWith("/models", StringComparison.OrdinalIgnoreCase)
                    ? rootUrl
                    : $"{rootUrl}/models";

                using var req = new HttpRequestMessage(HttpMethod.Get, endpoint);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                var resp = await _httpClient.SendAsync(req, cts.Token);
                var body = await resp.Content.ReadAsStringAsync(cts.Token);

                if (resp.IsSuccessStatusCode)
                {
                    result.Status = ResultStatusEnum.Succeeded;
                    result.Data = $"Image AI connection successful! Gateway reachable for model '{model}' (HTTP {(int)resp.StatusCode}).";
                    result.Message = "Image AI connection verified successfully.";
                }
                else
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = $"Image AI provider returned HTTP {(int)resp.StatusCode}: {TruncateString(body, 300)}";
                }

                return result;
            }
        }

        private static AiSettingsModel MapToDashboardModel(AiSettings settings)
        {
            var hasApiKey = !string.IsNullOrWhiteSpace(settings.ApiKey);
            var hasImageApiKey = !string.IsNullOrWhiteSpace(settings.ImageApiKey);
            return new AiSettingsModel
            {
                IsEnabled = settings.IsEnabled,
                Provider = settings.Provider,
                ApiKey = hasApiKey ? MaskApiKey(settings.ApiKey!) : string.Empty,
                HasApiKey = hasApiKey,
                BaseUrl = settings.BaseUrl,
                Model = settings.Model,
                Temperature = settings.Temperature,
                MaxTokens = settings.MaxTokens,
                TimeoutSeconds = settings.TimeoutSeconds,
                EnableResponseCache = settings.EnableResponseCache,
                CacheDurationMinutes = settings.CacheDurationMinutes,
                ImageProvider = string.IsNullOrWhiteSpace(settings.ImageProvider) ? "Gemini" : settings.ImageProvider,
                ImageApiKey = hasImageApiKey ? MaskApiKey(settings.ImageApiKey!) : string.Empty,
                HasImageApiKey = hasImageApiKey,
                ImageBaseUrl = settings.ImageBaseUrl,
                ImageModel = string.IsNullOrWhiteSpace(settings.ImageModel) ? "gemini-2.5-flash-image" : settings.ImageModel,
                ImageTimeoutSeconds = settings.ImageTimeoutSeconds > 0 ? settings.ImageTimeoutSeconds : 90
            };
        }

        private static string MaskApiKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            if (key.Length <= 8)
            {
                return "********";
            }

            var prefix = key[..Math.Min(4, key.Length / 2)];
            var suffix = key[^Math.Min(4, key.Length / 2)..];
            return $"{prefix}***{suffix}";
        }

        private static string TruncateString(string? text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            {
                return text ?? string.Empty;
            }
            return text[..maxLength] + "...";
        }
    }
}
