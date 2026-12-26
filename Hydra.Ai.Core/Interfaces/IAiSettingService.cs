using Hydra.Ai.Core.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Ai.Core.Interfaces
{
    public interface IAiSettingService
    {
        /// <summary>
        /// Gets the active AI settings (from database with fallback to appsettings.json)
        /// </summary>
        Task<AiSettings> GetCurrentSettingsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Synchronous accessor for in-request lookup
        /// </summary>
        AiSettings GetCurrentSettings();

        /// <summary>
        /// Gets the settings prepared for the dashboard (with API key masked/flagged)
        /// </summary>
        Task<Result<AiSettingsModel>> GetSettingsForDashboardAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds or updates settings from dashboard input
        /// </summary>
        Task<Result<AiSettingsModel>> AddOrUpdateSettingsAsync(AiSettingsModel model, CancellationToken cancellationToken = default);

        /// <summary>
        /// Tests the LLM connection with either specified credentials or existing settings
        /// </summary>
        Task<Result<string>> TestConnectionAsync(TestAiConnectionRequest? request = null, CancellationToken cancellationToken = default);
    }
}
