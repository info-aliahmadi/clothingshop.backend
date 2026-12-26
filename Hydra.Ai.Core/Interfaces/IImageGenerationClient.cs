using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Hydra.Ai.Core.Interfaces
{
    public record ReferenceImageInput(byte[] Bytes, string MimeType);

    public record GeneratedRawImage(byte[] Bytes, string MimeType);

    public interface IImageGenerationClient
    {
        Task<(List<GeneratedRawImage> Images, List<string> Warnings, string ProviderUsed)> GenerateImagesAsync(
            IReadOnlyList<ReferenceImageInput> referenceImages,
            string prompt,
            int count,
            string aspectRatio,
            string stylePreset,
            CancellationToken cancellationToken = default);
    }
}
