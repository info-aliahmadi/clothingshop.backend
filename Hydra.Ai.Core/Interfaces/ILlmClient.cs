namespace Hydra.Ai.Core.Interfaces
{
    public interface ILlmClient
    {
        /// <summary>
        /// Sends a prompt to the configured LLM and returns the raw string response.
        /// </summary>
        Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a prompt to the configured LLM requesting a JSON response, and parses it into type T.
        /// Falls back gracefully if JSON parsing fails.
        /// </summary>
        Task<T?> CompleteJsonAsync<T>(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default) where T : class;
    }
}
