namespace Hydra.Ai.Core.Models
{
    public class TestAiConnectionRequest
    {
        /// <summary>
        /// "text" (default) or "image"
        /// </summary>
        public string? Target { get; set; }
        public string? Provider { get; set; }
        public string? ApiKey { get; set; }
        public string? BaseUrl { get; set; }
        public string? Model { get; set; }
        public int? TimeoutSeconds { get; set; }
    }
}
