using System.Collections.Generic;

namespace Hydra.Ai.Core.Models
{
    public class GenerateProductImagesRequest
    {
        /// <summary>
        /// 0 to 3 base64-encoded reference product images (raw base64 or data:image/...;base64,...).
        /// Combined with ExistingImageIds, total reference images must be between 1 and 3.
        /// </summary>
        public List<string>? ReferenceImagesBase64 { get; set; }

        /// <summary>
        /// Optional 0 to 3 existing FileStorage image IDs from the product (e.g. when editing an existing product).
        /// </summary>
        public List<int>? ExistingImageIds { get; set; }

        /// <summary>
        /// Style preset: "studio" | "lifestyle" | "custom"
        /// </summary>
        public string StylePreset { get; set; } = "studio";

        /// <summary>
        /// Optional custom scene/background instructions, or primary prompt when StylePreset == "custom".
        /// </summary>
        public string? CustomPrompt { get; set; }

        /// <summary>
        /// Number of product images to generate (1 to 4).
        /// </summary>
        public int OutputCount { get; set; } = 2;

        /// <summary>
        /// Target aspect ratio: "1:1" | "4:5" | "4:3"
        /// </summary>
        public string AspectRatio { get; set; } = "1:1";

        /// <summary>
        /// Optional product title for scene context and FileUpload.Alt metadata.
        /// </summary>
        public string? ProductName { get; set; }

        /// <summary>
        /// Optional short summary for context-aware background styling.
        /// </summary>
        public string? ShortDescription { get; set; }

        /// <summary>
        /// Optional category names to tailor environment (e.g. toddler plush vs STEM building kit).
        /// </summary>
        public List<string>? CategoryNames { get; set; }
    }
}
