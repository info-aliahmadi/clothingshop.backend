namespace Hydra.Ai.Core.Models
{
    public class AiSettingsModel
    {
        public bool IsEnabled { get; set; } = true;

        /// <summary>
        /// Provider name: "Anthropic", "OpenAI", "Ollama", or "Mock"
        /// </summary>
        public string Provider { get; set; } = "Anthropic";

        /// <summary>
        /// API key (masked when returning to client; if blank on update, existing key is retained)
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Indicates if a valid API key is currently saved on the server
        /// </summary>
        public bool HasApiKey { get; set; }

        /// <summary>
        /// Optional custom BaseUrl (e.g. "https://api.openai.com/v1", "http://localhost:11434/v1", or "https://api.anthropic.com/v1")
        /// </summary>
        public string? BaseUrl { get; set; }

        /// <summary>
        /// Model identifier, e.g. "claude-fable-5", "claude-3-5-haiku-20241022", "gpt-4o-mini", "llama3.2"
        /// </summary>
        public string Model { get; set; } = "claude-fable-5";

        /// <summary>
        /// Temperature for generation (0.0 = deterministic, 1.0 = creative)
        /// </summary>
        public double Temperature { get; set; } = 0.3;

        /// <summary>
        /// Maximum tokens to generate
        /// </summary>
        public int MaxTokens { get; set; } = 3500;

        /// <summary>
        /// Request timeout in seconds
        /// </summary>
        public int TimeoutSeconds { get; set; } = 60;

        /// <summary>
        /// Whether response caching is enabled for AI gift recommendations
        /// </summary>
        public bool EnableResponseCache { get; set; } = true;

        /// <summary>
        /// Cache expiration time in minutes for AI gift finder results
        /// </summary>
        public int CacheDurationMinutes { get; set; } = 180;

        /// <summary>
        /// Image generation provider: "Gemini", "OpenAI", "OpenAICompatible", or "Mock"
        /// </summary>
        public string ImageProvider { get; set; } = "Gemini";

        /// <summary>
        /// Dedicated Image AI API key (masked when returning to client; if blank on update, existing key is retained)
        /// </summary>
        public string? ImageApiKey { get; set; }

        /// <summary>
        /// Indicates if a dedicated Image AI API key is saved on the server
        /// </summary>
        public bool HasImageApiKey { get; set; }

        /// <summary>
        /// Optional custom BaseUrl for Image AI provider
        /// </summary>
        public string? ImageBaseUrl { get; set; }

        /// <summary>
        /// Image generation model identifier, e.g. "gemini-2.5-flash-image", "gpt-image-1"
        /// </summary>
        public string ImageModel { get; set; } = "gemini-2.5-flash-image";

        /// <summary>
        /// Request timeout in seconds for image generation
        /// </summary>
        public int ImageTimeoutSeconds { get; set; } = 90;
    }
}
