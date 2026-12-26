using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace Hydra.Ai.Api.Services
{
    public class ImageGenerationClient : IImageGenerationClient
    {
        private readonly HttpClient _httpClient;
        private readonly IAiSettingService _aiSettingService;
        private readonly ILogger<ImageGenerationClient> _logger;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static readonly string[] ShotAngleHints =
        {
            "Composition 1: Clean hero three-quarter front angle, centered balanced framing, crisp commercial studio focus.",
            "Composition 2: Slightly elevated 30-degree perspective showcasing depth, form, and tactile surface details.",
            "Composition 3: Alternate eye-level side-front angle highlighting full silhouette and color harmony.",
            "Composition 4: Closer showcase framing emphasizing craftsmanship, material texture, and key features."
        };

        public ImageGenerationClient(
            HttpClient httpClient,
            IAiSettingService aiSettingService,
            ILogger<ImageGenerationClient> logger)
        {
            _httpClient = httpClient;
            _aiSettingService = aiSettingService;
            _logger = logger;
        }

        public async Task<(List<GeneratedRawImage> Images, List<string> Warnings, string ProviderUsed)> GenerateImagesAsync(
            IReadOnlyList<ReferenceImageInput> referenceImages,
            string prompt,
            int count,
            string aspectRatio,
            string stylePreset,
            CancellationToken cancellationToken = default)
        {
            var images = new List<GeneratedRawImage>();
            var warnings = new List<string>();
            var settings = _aiSettingService.GetCurrentSettings();

            if (!settings.IsEnabled)
            {
                warnings.Add("AI features are currently disabled in Dashboard AI Settings.");
                return (images, warnings, "Disabled");
            }

            var providerRaw = string.IsNullOrWhiteSpace(settings.ImageProvider) ? "Gemini" : settings.ImageProvider.Trim();
            var provider = providerRaw.ToLowerInvariant();
            var apiKey = !string.IsNullOrWhiteSpace(settings.ImageApiKey) ? settings.ImageApiKey : settings.ApiKey;

            // Offline / Mock fallback when Mock is selected or no API key is configured
            if (provider == "mock" || string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogInformation("Using Mock Image AI generator (provider={Provider}, hasKey={HasKey}).", providerRaw, !string.IsNullOrWhiteSpace(apiKey));
                var mockImages = GenerateMockCompositions(referenceImages, count, aspectRatio, stylePreset);
                return (mockImages, warnings, "Mock");
            }

            var timeoutSeconds = settings.ImageTimeoutSeconds > 0 ? settings.ImageTimeoutSeconds : 90;
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            try
            {
                if (provider == "gemini")
                {
                    await GenerateWithGeminiAsync(settings, apiKey, referenceImages, prompt, count, aspectRatio, images, warnings, timeoutCts.Token);
                    return (images, warnings, "Gemini");
                }

                await GenerateWithOpenAiOrGatewayAsync(settings, apiKey, referenceImages, prompt, count, aspectRatio, images, warnings, timeoutCts.Token);
                return (images, warnings, providerRaw);
            }
            catch (OperationCanceledException)
            {
                warnings.Add($"Image generation timed out after {timeoutSeconds}s.");
                return (images, warnings, providerRaw);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Image generation failed with provider {Provider}.", providerRaw);
                warnings.Add($"Image provider error: {ex.Message}");
                return (images, warnings, providerRaw);
            }
        }

        private async Task GenerateWithGeminiAsync(
            AiSettings settings,
            string apiKey,
            IReadOnlyList<ReferenceImageInput> referenceImages,
            string basePrompt,
            int count,
            string aspectRatio,
            List<GeneratedRawImage> output,
            List<string> warnings,
            CancellationToken cancellationToken)
        {
            var rootUrl = string.IsNullOrWhiteSpace(settings.ImageBaseUrl)
                ? "https://generativelanguage.googleapis.com/v1beta"
                : settings.ImageBaseUrl.TrimEnd('/');

            var model = string.IsNullOrWhiteSpace(settings.ImageModel)
                ? "gemini-2.5-flash-image"
                : settings.ImageModel.Trim().TrimStart('/');
            if (model.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
            {
                model = model["models/".Length..];
            }

            var endpoint = $"{rootUrl}/models/{model}:generateContent";
            using var throttle = new SemaphoreSlim(2, 2);

            var tasks = Enumerable.Range(0, count).Select(async index =>
            {
                await throttle.WaitAsync(cancellationToken);
                try
                {
                    var shotPrompt = $"{basePrompt}\n\n{ShotAngleHints[index % ShotAngleHints.Length]}";
                    var parts = new List<object>();

                    foreach (var refImg in referenceImages)
                    {
                        parts.Add(new
                        {
                            inline_data = new
                            {
                                mime_type = refImg.MimeType,
                                data = Convert.ToBase64String(refImg.Bytes)
                            }
                        });
                    }

                    parts.Add(new { text = shotPrompt });

                    var rawImg = await SendGeminiSingleShotAsync(endpoint, apiKey, parts, aspectRatio, includeImageConfig: true, cancellationToken);
                    if (rawImg.Image == null && rawImg.ShouldRetryWithoutAspectConfig)
                    {
                        rawImg = await SendGeminiSingleShotAsync(endpoint, apiKey, parts, aspectRatio, includeImageConfig: false, cancellationToken);
                    }

                    return rawImg;
                }
                finally
                {
                    throttle.Release();
                }
            }).ToArray();

            var results = await Task.WhenAll(tasks);
            foreach (var res in results)
            {
                if (res.Image != null)
                {
                    output.Add(res.Image);
                }
                else if (!string.IsNullOrWhiteSpace(res.Warning))
                {
                    warnings.Add(res.Warning!);
                }
            }
        }

        private async Task<(GeneratedRawImage? Image, string? Warning, bool ShouldRetryWithoutAspectConfig)> SendGeminiSingleShotAsync(
            string endpoint,
            string apiKey,
            List<object> parts,
            string aspectRatio,
            bool includeImageConfig,
            CancellationToken cancellationToken)
        {
            object generationConfig = includeImageConfig && !string.IsNullOrWhiteSpace(aspectRatio)
                ? new
                {
                    responseModalities = new[] { "TEXT", "IMAGE" },
                    imageConfig = new { aspectRatio }
                }
                : new
                {
                    responseModalities = new[] { "TEXT", "IMAGE" }
                };

            var payload = new
            {
                contents = new[]
                {
                    new { role = "user", parts }
                },
                generationConfig
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Add("x-goog-api-key", apiKey);
            req.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

            using var resp = await _httpClient.SendAsync(req, cancellationToken);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);

            if (!resp.IsSuccessStatusCode)
            {
                if (includeImageConfig && (int)resp.StatusCode == 400 && body.Contains("imageConfig", StringComparison.OrdinalIgnoreCase))
                {
                    return (null, null, true);
                }

                _logger.LogWarning("Gemini image API returned {StatusCode}: {Body}", resp.StatusCode, body);
                return (null, $"Gemini API HTTP {(int)resp.StatusCode}: {Truncate(body, 200)}", false);
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array)
            {
                foreach (var candidate in candidates.EnumerateArray())
                {
                    if (!candidate.TryGetProperty("content", out var content) ||
                        !content.TryGetProperty("parts", out var respParts) ||
                        respParts.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var part in respParts.EnumerateArray())
                    {
                        if ((part.TryGetProperty("inlineData", out var inlineData) ||
                             part.TryGetProperty("inline_data", out inlineData)) &&
                            inlineData.ValueKind == JsonValueKind.Object)
                        {
                            var b64 = inlineData.TryGetProperty("data", out var d) ? d.GetString() : null;
                            var mime = inlineData.TryGetProperty("mimeType", out var m)
                                ? m.GetString()
                                : (inlineData.TryGetProperty("mime_type", out var m2) ? m2.GetString() : "image/png");

                            if (!string.IsNullOrWhiteSpace(b64))
                            {
                                return (new GeneratedRawImage(Convert.FromBase64String(b64), mime ?? "image/png"), null, false);
                            }
                        }
                    }
                }
            }

            return (null, "Gemini response did not include an image part.", false);
        }

        private async Task GenerateWithOpenAiOrGatewayAsync(
            AiSettings settings,
            string apiKey,
            IReadOnlyList<ReferenceImageInput> referenceImages,
            string prompt,
            int count,
            string aspectRatio,
            List<GeneratedRawImage> output,
            List<string> warnings,
            CancellationToken cancellationToken)
        {
            var baseUrl = string.IsNullOrWhiteSpace(settings.ImageBaseUrl)
                ? "https://api.openai.com/v1"
                : settings.ImageBaseUrl.TrimEnd('/');

            var model = string.IsNullOrWhiteSpace(settings.ImageModel)
                ? "gpt-image-1"
                : settings.ImageModel.Trim();

            // Gateways like OpenRouter or custom chat/completions multimodal endpoints
            var useChatCompletions = baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase) ||
                                     (model.Contains('/') && !baseUrl.Contains("api.openai.com", StringComparison.OrdinalIgnoreCase));

            if (useChatCompletions)
            {
                await GenerateViaChatMultimodalGatewayAsync(baseUrl, apiKey, model, referenceImages, prompt, count, output, warnings, cancellationToken);
                return;
            }

            var endpoint = baseUrl.EndsWith("/images/edits", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/images/edits";

            var size = aspectRatio switch
            {
                "4:5" => "1024x1536",
                "4:3" => "1536x1024",
                _ => "1024x1024"
            };

            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(model), "model");
            form.Add(new StringContent(prompt), "prompt");
            form.Add(new StringContent(count.ToString()), "n");
            form.Add(new StringContent(size), "size");

            var fieldName = referenceImages.Count > 1 ? "image[]" : "image";
            for (var i = 0; i < referenceImages.Count; i++)
            {
                var refImg = referenceImages[i];
                var ext = refImg.MimeType.Contains("jpeg", StringComparison.OrdinalIgnoreCase) ? ".jpg" : ".png";
                var imgContent = new ByteArrayContent(refImg.Bytes);
                imgContent.Headers.ContentType = new MediaTypeHeaderValue(refImg.MimeType);
                form.Add(imgContent, fieldName, $"reference-{i + 1}{ext}");
            }

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            req.Content = form;

            using var resp = await _httpClient.SendAsync(req, cancellationToken);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);

            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("OpenAI /images/edits returned {StatusCode}: {Body}", resp.StatusCode, body);
                warnings.Add($"Image API HTTP {(int)resp.StatusCode}: {Truncate(body, 220)}");
                return;
            }

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("data", out var dataArr) || dataArr.ValueKind != JsonValueKind.Array)
            {
                warnings.Add("Image API response did not contain a 'data' array.");
                return;
            }

            foreach (var item in dataArr.EnumerateArray())
            {
                if (item.TryGetProperty("b64_json", out var b64Prop) && b64Prop.ValueKind == JsonValueKind.String)
                {
                    var b64 = b64Prop.GetString();
                    if (!string.IsNullOrWhiteSpace(b64))
                    {
                        output.Add(new GeneratedRawImage(Convert.FromBase64String(b64), "image/png"));
                    }
                }
                else if (item.TryGetProperty("url", out var urlProp) && urlProp.ValueKind == JsonValueKind.String)
                {
                    var url = urlProp.GetString();
                    if (!string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.Absolute, out var imgUri))
                    {
                        var bytes = await _httpClient.GetByteArrayAsync(imgUri, cancellationToken);
                        output.Add(new GeneratedRawImage(bytes, "image/png"));
                    }
                }
            }
        }

        private async Task GenerateViaChatMultimodalGatewayAsync(
            string baseUrl,
            string apiKey,
            string model,
            IReadOnlyList<ReferenceImageInput> referenceImages,
            string basePrompt,
            int count,
            List<GeneratedRawImage> output,
            List<string> warnings,
            CancellationToken cancellationToken)
        {
            var endpoint = baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/chat/completions";

            for (var index = 0; index < count; index++)
            {
                var contentList = new List<object>();
                foreach (var refImg in referenceImages)
                {
                    contentList.Add(new
                    {
                        type = "image_url",
                        image_url = new
                        {
                            url = $"data:{refImg.MimeType};base64,{Convert.ToBase64String(refImg.Bytes)}"
                        }
                    });
                }

                contentList.Add(new
                {
                    type = "text",
                    text = $"{basePrompt}\n\n{ShotAngleHints[index % ShotAngleHints.Length]}"
                });

                var payload = new
                {
                    model,
                    modalities = new[] { "image", "text" },
                    messages = new[]
                    {
                        new { role = "user", content = contentList }
                    }
                };

                using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                req.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

                using var resp = await _httpClient.SendAsync(req, cancellationToken);
                var body = await resp.Content.ReadAsStringAsync(cancellationToken);

                if (!resp.IsSuccessStatusCode)
                {
                    warnings.Add($"Gateway HTTP {(int)resp.StatusCode}: {Truncate(body, 200)}");
                    continue;
                }

                var extracted = TryExtractImageFromChatCompletion(body);
                if (extracted != null)
                {
                    output.Add(extracted);
                }
                else
                {
                    warnings.Add($"Shot {index + 1}: gateway response did not include an image.");
                }
            }
        }

        private static GeneratedRawImage? TryExtractImageFromChatCompletion(string jsonBody)
        {
            using var doc = JsonDocument.Parse(jsonBody);
            if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            {
                return null;
            }

            var msg = choices[0].GetProperty("message");

            // OpenRouter style: message.images[].image_url.url = "data:image/png;base64,..."
            if (msg.TryGetProperty("images", out var imagesArr) && imagesArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var imgItem in imagesArr.EnumerateArray())
                {
                    if (imgItem.TryGetProperty("image_url", out var urlObj) &&
                        urlObj.TryGetProperty("url", out var urlProp))
                    {
                        var parsed = ParseDataUri(urlProp.GetString());
                        if (parsed != null) return parsed;
                    }
                }
            }

            // Inline markdown data URI fallback
            if (msg.TryGetProperty("content", out var contentProp) && contentProp.ValueKind == JsonValueKind.String)
            {
                var text = contentProp.GetString() ?? string.Empty;
                var match = Regex.Match(text, @"data:(?<mime>image/[a-zA-Z0-9.+-]+);base64,(?<b64>[A-Za-z0-9+/=]+)");
                if (match.Success)
                {
                    return new GeneratedRawImage(
                        Convert.FromBase64String(match.Groups["b64"].Value),
                        match.Groups["mime"].Value);
                }
            }

            return null;
        }

        private static GeneratedRawImage? ParseDataUri(string? uri)
        {
            if (string.IsNullOrWhiteSpace(uri)) return null;
            var match = Regex.Match(uri, @"^data:(?<mime>image/[a-zA-Z0-9.+-]+);base64,(?<b64>.+)$");
            if (!match.Success) return null;
            return new GeneratedRawImage(
                Convert.FromBase64String(match.Groups["b64"].Value),
                match.Groups["mime"].Value);
        }

        private static List<GeneratedRawImage> GenerateMockCompositions(
            IReadOnlyList<ReferenceImageInput> referenceImages,
            int count,
            string aspectRatio,
            string stylePreset)
        {
            var outputs = new List<GeneratedRawImage>();
            var (canvasW, canvasH) = aspectRatio switch
            {
                "4:5" => (1024, 1280),
                "4:3" => (1200, 900),
                _ => (1024, 1024)
            };

            var sourceBitmaps = new List<SKBitmap>();
            try
            {
                foreach (var refInput in referenceImages)
                {
                    using var skData = SKData.CreateCopy(refInput.Bytes);
                    var bmp = SKBitmap.Decode(skData);
                    if (bmp != null) sourceBitmaps.Add(bmp);
                }

                for (var i = 0; i < count; i++)
                {
                    using var surface = SKSurface.Create(new SKImageInfo(canvasW, canvasH, SKColorType.Rgba8888, SKAlphaType.Premul));
                    var canvas = surface.Canvas;

                    var isLifestyle = stylePreset.Equals("lifestyle", StringComparison.OrdinalIgnoreCase);
                    var isCustom = stylePreset.Equals("custom", StringComparison.OrdinalIgnoreCase);

                    // Backdrop gradient
                    var topColor = isLifestyle
                        ? new SKColor(254, 246, 234)
                        : isCustom
                            ? new SKColor(240, 245, 255)
                            : new SKColor(250, 251, 253);
                    var bottomColor = isLifestyle
                        ? new SKColor(243, 226, 203)
                        : isCustom
                            ? new SKColor(224, 234, 252)
                            : new SKColor(238, 241, 246);

                    using (var bgPaint = new SKPaint())
                    using (var shader = SKShader.CreateLinearGradient(
                        new SKPoint(0, 0),
                        new SKPoint(0, canvasH),
                        new[] { topColor, bottomColor },
                        null,
                        SKShaderTileMode.Clamp))
                    {
                        bgPaint.Shader = shader;
                        canvas.DrawRect(0, 0, canvasW, canvasH, bgPaint);
                    }

                    // Soft ambient tabletop / floor horizon for lifestyle & studio depth
                    using (var surfacePaint = new SKPaint { IsAntialias = true })
                    {
                        surfacePaint.Color = isLifestyle
                            ? new SKColor(228, 204, 174, 180)
                            : new SKColor(255, 255, 255, 220);
                        canvas.DrawRect(0, canvasH * 0.72f, canvasW, canvasH * 0.28f, surfacePaint);
                    }

                    // Soft contact shadow ellipse
                    using (var shadowPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Color = new SKColor(30, 35, 50, 38),
                        MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 24)
                    })
                    {
                        canvas.DrawOval(canvasW * 0.5f, canvasH * 0.77f, canvasW * 0.27f, canvasH * 0.045f, shadowPaint);
                    }

                    if (sourceBitmaps.Count > 0)
                    {
                        var chosenBmp = sourceBitmaps[i % sourceBitmaps.Count];
                        using var skImg = SKImage.FromBitmap(chosenBmp);

                        var scaleFactor = (i % 4) switch
                        {
                            0 => 0.70f,
                            1 => 0.65f,
                            2 => 0.74f,
                            _ => 0.78f
                        };

                        var maxBoxW = canvasW * scaleFactor;
                        var maxBoxH = canvasH * scaleFactor;
                        var ratio = Math.Min(maxBoxW / chosenBmp.Width, maxBoxH / chosenBmp.Height);
                        var drawW = chosenBmp.Width * ratio;
                        var drawH = chosenBmp.Height * ratio;
                        var left = (canvasW - drawW) / 2f;
                        var top = (canvasH * 0.74f) - drawH * 0.92f;

                        canvas.Save();
                        var slightAngle = (i % 4) switch
                        {
                            1 => -2.2f,
                            2 => 2.2f,
                            _ => 0f
                        };
                        if (Math.Abs(slightAngle) > 0.01f)
                        {
                            canvas.RotateDegrees(slightAngle, canvasW / 2f, canvasH / 2f);
                        }

                        canvas.Translate(left, top);
                        canvas.Scale(drawW / chosenBmp.Width, drawH / chosenBmp.Height);
                        canvas.DrawImage(skImg, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                        canvas.Restore();
                    }

                    canvas.Flush();
                    using var snapshot = surface.Snapshot();
                    using var encoded = snapshot.Encode(SKEncodedImageFormat.Png, 95);
                    outputs.Add(new GeneratedRawImage(encoded.ToArray(), "image/png"));
                }
            }
            finally
            {
                foreach (var bmp in sourceBitmaps)
                {
                    bmp.Dispose();
                }
            }

            return outputs;
        }

        private static string Truncate(string? value, int maxLen)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLen) return value ?? string.Empty;
            return value[..maxLen] + "...";
        }
    }
}
