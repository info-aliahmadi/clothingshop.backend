using Hydra.Auth.Domain;
using Hydra.Kernel.Data;

namespace Hydra.Crm.Core.Domain.Push
{
    public class PushSubscription : BaseEntity<int>
    {
        public int UserId { get; set; }
        public virtual User User { get; set; }

        /// <summary>Push service endpoint URL.</summary>
        public string Endpoint { get; set; } = string.Empty;

        public string P256dh { get; set; } = string.Empty;

        public string Auth { get; set; } = string.Empty;

        /// <summary>Optional client label: dashboard | storefront</summary>
        public string? Client { get; set; }

        public DateTime CreatedOnUtc { get; set; }

        public DateTime? LastUsedOnUtc { get; set; }
    }
}
