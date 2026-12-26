using Microsoft.AspNetCore.Builder;

namespace Hydra.Infrastructure.Social
{
    public static class SocialJobStartup
    {
        /// <summary>
        /// Reserved hook for cross-module social background jobs.
        /// Instagram recurring jobs are registered from Hydra.Socials.Api (IHostedService).
        /// </summary>
        public static void UseSocialJob(this WebApplication app)
        {
        }
    }
}
