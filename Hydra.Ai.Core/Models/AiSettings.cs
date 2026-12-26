namespace Hydra.Ai.Core.Models
{
    public class AiSettings
    {
        public const string SectionName = "AiSettings";

        /// <summary>
        /// Provider name: "OpenAI", "Anthropic", "Ollama", or "Mock"
        /// </summary>
        public string Provider { get; set; } = "OpenAI";

        /// <summary>
        /// API key for the LLM provider (or empty for local Ollama / Mock)
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Optional custom BaseUrl (e.g. "https://api.openai.com/v1", "http://localhost:11434/v1", or "https://api.anthropic.com/v1")
        /// </summary>
        public string? BaseUrl { get; set; }

        /// <summary>
        /// Model identifier, e.g. "gpt-4o-mini", "claude-3-5-haiku-20241022", "llama3.2"
        /// </summary>
        public string Model { get; set; } = "gpt-4o-mini";

        /// <summary>
        /// Temperature for generation (0.0 = deterministic, 1.0 = creative)
        /// </summary>
        public double Temperature { get; set; } = 0.2;

        /// <summary>
        /// Maximum tokens to generate
        /// </summary>
        public int MaxTokens { get; set; } = 3000;

        /// <summary>
        /// Request timeout in seconds
        /// </summary>
        public int TimeoutSeconds { get; set; } = 15;

        /// <summary>
        /// Master switch to enable/disable AI features
        /// </summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>
        /// Whether response caching is enabled for AI gift recommendations
        /// </summary>
        public bool EnableResponseCache { get; set; } = true;

        /// <summary>
        /// Cache expiration time in minutes for AI gift finder results (defaults to 180 min / 3 hours)
        /// </summary>
        public int CacheDurationMinutes { get; set; } = 180;

        /// <summary>
        /// Image generation provider: "Gemini", "OpenAI", "OpenAICompatible", or "Mock"
        /// </summary>
        public string ImageProvider { get; set; } = "Gemini";

        /// <summary>
        /// Optional dedicated API key for Image AI (falls back to ApiKey when empty and provider matches)
        /// </summary>
        public string? ImageApiKey { get; set; }

        /// <summary>
        /// Optional custom BaseUrl for Image AI (e.g. "https://generativelanguage.googleapis.com/v1beta" or "https://api.openai.com/v1")
        /// </summary>
        public string? ImageBaseUrl { get; set; }

        /// <summary>
        /// Image model identifier, e.g. "gemini-2.5-flash-image", "gpt-image-1"
        /// </summary>
        public string ImageModel { get; set; } = "gemini-2.5-flash-image";

        /// <summary>
        /// Request timeout in seconds for image generation calls
        /// </summary>
        public int ImageTimeoutSeconds { get; set; } = 90;
    }
}
