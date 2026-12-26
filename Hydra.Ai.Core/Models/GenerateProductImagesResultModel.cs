using System.Collections.Generic;
using Hydra.FileStorage.Core.Models;

namespace Hydra.Ai.Core.Models
{
    public class GeneratedProductImageItemModel
    {
        /// <summary>
        /// Uploaded FileStorage entity ready to assign to imagePreviewId or images[].
        /// </summary>
        public FileUploadModel File { get; set; } = new();

        /// <summary>
        /// Suggested placement: "cover" or "gallery"
        /// </summary>
        public string SuggestedRole { get; set; } = "gallery";

        /// <summary>
        /// Style preset applied when generating this image.
        /// </summary>
        public string StyleUsed { get; set; } = "studio";
    }

    public class GenerateProductImagesResultModel
    {
        /// <summary>
        /// Generated images persisted immediately via IFileStorageService.
        /// </summary>
        public List<GeneratedProductImageItemModel> Images { get; set; } = new();

        /// <summary>
        /// Non-fatal warnings if individual shots failed while others succeeded.
        /// </summary>
        public List<string> Warnings { get; set; } = new();

        /// <summary>
        /// Provider used to fulfill the generation request.
        /// </summary>
        public string ProviderUsed { get; set; } = string.Empty;
    }
}
