using System.Text;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Hydra.FileStorage.Core.Interfaces;
using Hydra.FileStorage.Core.Models;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace Hydra.Ai.Api.Services
{
    public class AiProductImageService : IAiProductImageService
    {
        private const int MaxReferenceImages = 3;
        private const int MaxGeneratedImages = 4;
        private const int MaxInputBytesPerImage = 15 * 1024 * 1024; // 15 MB safety cap

        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private readonly IImageGenerationClient _imageClient;
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<AiProductImageService> _logger;

        public AiProductImageService(
            IImageGenerationClient imageClient,
            IFileStorageService fileStorageService,
            ILogger<AiProductImageService> logger)
        {
            _imageClient = imageClient;
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        public async Task<Result<GenerateProductImagesResultModel>> GenerateProductImagesAsync(
            int userId,
            GenerateProductImagesRequest request,
            CancellationToken cancellationToken = default)
        {
            var result = new Result<GenerateProductImagesResultModel>
            {
                Data = new GenerateProductImagesResultModel()
            };

            var stylePreset = NormalizeStylePreset(request.StylePreset);
            if (stylePreset == "custom" && string.IsNullOrWhiteSpace(request.CustomPrompt))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Custom prompt is required when 'Custom' style mode is selected.";
                return result;
            }

            var outputCount = Math.Clamp(request.OutputCount <= 0 ? 2 : request.OutputCount, 1, MaxGeneratedImages);
            var aspectRatio = NormalizeAspectRatio(request.AspectRatio);

            // Step 1: Collect & validate 1..3 reference images (from base64 uploads + optional existing product image IDs)
            var (referenceInputs, inputError) = await LoadAndValidateReferenceImagesAsync(request, cancellationToken);
            if (inputError != null)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = inputError;
                return result;
            }

            // Step 2: Build garment-fidelity e-commerce photography prompt
            var prompt = BuildPhotographyPrompt(request, stylePreset, referenceInputs.Count);

            // Step 3: Call Image AI provider
            var (rawImages, warnings, providerUsed) = await _imageClient.GenerateImagesAsync(
                referenceInputs,
                prompt,
                outputCount,
                aspectRatio,
                stylePreset,
                cancellationToken);

            result.Data.ProviderUsed = providerUsed;
            result.Data.Warnings.AddRange(warnings);

            if (rawImages.Count == 0)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = warnings.Count > 0
                    ? string.Join(" | ", warnings)
                    : "AI model did not return any generated images.";
                return result;
            }

            // Step 4: Normalize each generated image to FileStorage-compatible PNG/JPEG and upload immediately via FileStorage
            var altText = !string.IsNullOrWhiteSpace(request.ProductName)
                ? request.ProductName.Trim()
                : "AI Generated Product Image";

            for (var i = 0; i < rawImages.Count; i++)
            {
                try
                {
                    var normalized = EnsureFileStorageCompatibleImage(rawImages[i].Bytes);
                    if (normalized == null)
                    {
                        result.Data.Warnings.Add($"Generated image #{i + 1} could not be decoded into a valid image.");
                        continue;
                    }

                    var (bytesToSave, extension) = normalized.Value;
                    var cleanFileName = $"ai-gen-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6]}{extension}";

                    var uploadModel = new FileUploadModel
                    {
                        FileName = cleanFileName,
                        Alt = altText,
                        Tags = "ai-generated"
                    };

                    var uploadResult = await _fileStorageService.UploadFromBytesAsync(
                        userId,
                        uploadModel,
                        "Rename",
                        bytesToSave,
                        cancellationToken);

                    if (uploadResult.Succeeded && uploadResult.Data != null)
                    {
                        result.Data.Images.Add(new GeneratedProductImageItemModel
                        {
                            File = uploadResult.Data,
                            SuggestedRole = i == 0 && stylePreset == "studio" ? "cover" : (i == 0 ? "cover" : "gallery"),
                            StyleUsed = stylePreset
                        });
                    }
                    else
                    {
                        var reason = !string.IsNullOrWhiteSpace(uploadResult.Message)
                            ? uploadResult.Message
                            : uploadResult.Status.ToString();
                        result.Data.Warnings.Add($"FileStorage upload failed for image #{i + 1}: {reason}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to persist AI-generated product image #{Index} to FileStorage.", i + 1);
                    result.Data.Warnings.Add($"Error saving image #{i + 1}: {ex.Message}");
                }
            }

            if (result.Data.Images.Count == 0)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = result.Data.Warnings.Count > 0
                    ? string.Join(" | ", result.Data.Warnings)
                    : "Generated images failed FileStorage validation.";
                return result;
            }

            result.Status = ResultStatusEnum.Succeeded;
            result.Message = $"Successfully generated and uploaded {result.Data.Images.Count} product image(s).";
            return result;
        }

        private async Task<(List<ReferenceImageInput> Inputs, string? ErrorMessage)> LoadAndValidateReferenceImagesAsync(
            GenerateProductImagesRequest request,
            CancellationToken cancellationToken)
        {
            var inputs = new List<ReferenceImageInput>();

            // 1. Existing FileStorage images (if admin selected existing product photos)
            if (request.ExistingImageIds is { Count: > 0 })
            {
                var distinctIds = request.ExistingImageIds.Where(id => id > 0).Distinct().Take(MaxReferenceImages).ToArray();
                if (distinctIds.Length > 0)
                {
                    var filesResult = await _fileStorageService.GetFilesInfoByIds(distinctIds);
                    if (filesResult.Succeeded && filesResult.Data != null)
                    {
                        var uploadsRoot = HydraHelper.GetUploadsDirectory();
                        foreach (var fileInfo in filesResult.Data)
                        {
                            if (inputs.Count >= MaxReferenceImages) break;
                            var diskPath = Path.Combine(uploadsRoot, fileInfo.Directory ?? "images", fileInfo.FileName);
                            if (!File.Exists(diskPath)) continue;

                            var bytes = await File.ReadAllBytesAsync(diskPath, cancellationToken);
                            var validated = ValidateAndNormalizeInputImage(bytes);
                            if (validated != null)
                            {
                                inputs.Add(validated);
                            }
                        }
                    }
                }
            }

            // 2. Newly uploaded base64 reference photos
            if (request.ReferenceImagesBase64 is { Count: > 0 })
            {
                foreach (var rawB64 in request.ReferenceImagesBase64)
                {
                    if (inputs.Count >= MaxReferenceImages) break;
                    if (string.IsNullOrWhiteSpace(rawB64)) continue;

                    byte[] decodedBytes;
                    try
                    {
                        var commaIndex = rawB64.IndexOf(',');
                        var pureBase64 = commaIndex >= 0 ? rawB64[(commaIndex + 1)..].Trim() : rawB64.Trim();
                        decodedBytes = Convert.FromBase64String(pureBase64);
                    }
                    catch
                    {
                        return (inputs, "One of the uploaded reference images is not valid base64 data.");
                    }

                    if (decodedBytes.Length > MaxInputBytesPerImage)
                    {
                        return (inputs, "Reference image exceeds maximum allowed size (15 MB).");
                    }

                    var validated = ValidateAndNormalizeInputImage(decodedBytes);
                    if (validated == null)
                    {
                        return (inputs, "One of the uploaded files is not a valid image format.");
                    }

                    inputs.Add(validated);
                }
            }

            if (inputs.Count == 0)
            {
                return (inputs, "Please upload between 1 and 3 reference product images.");
            }

            if (inputs.Count > MaxReferenceImages)
            {
                inputs = inputs.Take(MaxReferenceImages).ToList();
            }

            return (inputs, null);
        }

        private static ReferenceImageInput? ValidateAndNormalizeInputImage(byte[] rawBytes)
        {
            if (rawBytes == null || rawBytes.Length < 64) return null;

            using var skData = SKData.CreateCopy(rawBytes);
            using var codec = SKCodec.Create(skData);
            if (codec == null) return null;

            using var bitmap = SKBitmap.Decode(codec);
            if (bitmap == null || bitmap.Width < 16 || bitmap.Height < 16) return null;

            // Downscale huge inputs (>1536px) cleanly if needed and normalize to PNG/JPEG for AI APIs
            const int maxDim = 1536;
            if (bitmap.Width <= maxDim && bitmap.Height <= maxDim && StartsWithPngSignature(rawBytes))
            {
                return new ReferenceImageInput(rawBytes, "image/png");
            }

            if (bitmap.Width <= maxDim && bitmap.Height <= maxDim && StartsWithJfifOrExifJpeg(rawBytes))
            {
                return new ReferenceImageInput(rawBytes, "image/jpeg");
            }

            var ratio = Math.Min(1.0f, Math.Min((float)maxDim / bitmap.Width, (float)maxDim / bitmap.Height));
            var targetW = Math.Max(1, (int)Math.Round(bitmap.Width * ratio));
            var targetH = Math.Max(1, (int)Math.Round(bitmap.Height * ratio));

            using var surface = SKSurface.Create(new SKImageInfo(targetW, targetH, SKColorType.Rgba8888, SKAlphaType.Premul));
            if (surface == null) return null;

            using var img = SKImage.FromBitmap(bitmap);
            surface.Canvas.Clear(SKColors.Transparent);
            surface.Canvas.Save();
            surface.Canvas.Scale((float)targetW / bitmap.Width, (float)targetH / bitmap.Height);
            surface.Canvas.DrawImage(img, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            surface.Canvas.Restore();
            surface.Canvas.Flush();

            using var snap = surface.Snapshot();
            using var encoded = snap.Encode(SKEncodedImageFormat.Png, 95);
            return new ReferenceImageInput(encoded.ToArray(), "image/png");
        }

        /// <summary>
        /// Guarantees that returned bytes strictly satisfy Hydra.FileStorage Whitelist + SignatureVerify (.png or JFIF/EXIF .jpg, >=1024 bytes).
        /// Re-encodes WebP or non-JFIF JPEG streams to standard PNG via SkiaSharp.
        /// </summary>
        private static (byte[] Bytes, string Extension)? EnsureFileStorageCompatibleImage(byte[] rawBytes)
        {
            if (rawBytes == null || rawBytes.Length == 0) return null;

            if (rawBytes.Length >= 1024 && StartsWithPngSignature(rawBytes))
            {
                return (rawBytes, ".png");
            }

            if (rawBytes.Length >= 1024 && StartsWithJfifOrExifJpeg(rawBytes))
            {
                return (rawBytes, ".jpg");
            }

            using var skData = SKData.CreateCopy(rawBytes);
            using var bitmap = SKBitmap.Decode(skData);
            if (bitmap == null || bitmap.Width < 16 || bitmap.Height < 16)
            {
                return null;
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
            var pngBytes = encoded.ToArray();
            return pngBytes.Length >= 1024 ? (pngBytes, ".png") : null;
        }

        private static bool StartsWithPngSignature(byte[] bytes)
        {
            if (bytes.Length < PngSignature.Length) return false;
            for (var i = 0; i < PngSignature.Length; i++)
            {
                if (bytes[i] != PngSignature[i]) return false;
            }
            return true;
        }

        private static bool StartsWithJfifOrExifJpeg(byte[] bytes)
        {
            return bytes.Length >= 4 &&
                   bytes[0] == 0xFF &&
                   bytes[1] == 0xD8 &&
                   bytes[2] == 0xFF &&
                   (bytes[3] == 0xE0 || bytes[3] == 0xE1 || bytes[3] == 0xE8);
        }

        private static string NormalizeStylePreset(string? preset)
        {
            var clean = (preset ?? "studio").Trim().ToLowerInvariant();
            return clean is "studio" or "lifestyle" or "custom" ? clean : "studio";
        }

        private static string NormalizeAspectRatio(string? ratio)
        {
            var clean = (ratio ?? "1:1").Trim();
            return clean is "1:1" or "4:5" or "4:3" ? clean : "1:1";
        }

        private static string BuildPhotographyPrompt(
            GenerateProductImagesRequest request,
            string stylePreset,
            int referenceCount)
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are an expert commercial e-commerce product photographer for 'ClothShop', a premium clothing store.");
            sb.AppendLine($"You are given {referenceCount} reference image(s) of the EXACT SAME physical product.");
            sb.AppendLine("STRICT PRODUCT IDENTITY RULES:");
            sb.AppendLine("- Preserve the exact garment shape, cut, proportions, colors, fabric texture, weave, and any printed graphics or logos shown in the reference photo(s).");
            sb.AppendLine("- Do NOT change the garment design, do NOT alter colors, and do NOT add text overlays, watermarks, price tags, or collage borders.");
            sb.AppendLine("- Do NOT depict realistic human faces.");

            if (!string.IsNullOrWhiteSpace(request.ProductName))
            {
                sb.AppendLine($"Product Name: {request.ProductName.Trim()}");
            }

            if (request.CategoryNames is { Count: > 0 })
            {
                sb.AppendLine($"Product Categories: {string.Join(", ", request.CategoryNames)}");
            }

            if (!string.IsNullOrWhiteSpace(request.ShortDescription))
            {
                sb.AppendLine($"Product Context: {request.ShortDescription.Trim()}");
            }

            sb.AppendLine();
            switch (stylePreset)
            {
                case "lifestyle":
                    sb.AppendLine("STYLE DIRECTION — LIFESTYLE / WARDROBE SCENE:");
                    sb.AppendLine("Style the exact garment naturally on a wooden hanger against a warm textured wall, or flat-laid on a light-oak surface with neutral linen backdrop.");
                    sb.AppendLine("Use soft natural window daylight, gentle shallow depth-of-field bokeh in the background (minimal wardrobe ambiance, folded garments, neutral tones), and realistic contact shadows.");
                    break;

                case "custom":
                    sb.AppendLine("STYLE DIRECTION — CUSTOM SCENE:");
                    sb.AppendLine(request.CustomPrompt!.Trim());
                    break;

                default:
                    sb.AppendLine("STYLE DIRECTION — STUDIO PACKSHOT (CLEAN E-COMMERCE COVER):");
                    sb.AppendLine("Place the exact product on a seamless pure white to ultra-soft warm neutral studio cyclorama background (#FAFAFC).");
                    sb.AppendLine("Use diffused softbox key + rim lighting, natural grounded contact shadow beneath the product, tack-sharp edges, and catalog-ready framing.");
                    break;
            }

            if (stylePreset != "custom" && !string.IsNullOrWhiteSpace(request.CustomPrompt))
            {
                sb.AppendLine($"Additional Direction: {request.CustomPrompt.Trim()}");
            }

            return sb.ToString();
        }
    }
}
