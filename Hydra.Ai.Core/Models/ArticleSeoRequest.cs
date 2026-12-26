using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Ai.Core.Models
{
    public class ArticleSeoRequest
    {
        [Required]
        public string Subject { get; set; } = string.Empty;

        public string? Body { get; set; }

        public List<string>? Tags { get; set; }

        public List<string>? Topics { get; set; }

        public string TargetLanguage { get; set; } = "fa";
    }
}
