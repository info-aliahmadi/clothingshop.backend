namespace Hydra.Crm.Core.Models.Push
{
    public class PushSubscriptionModel
    {
        public string Endpoint { get; set; } = string.Empty;
        public string P256dh { get; set; } = string.Empty;
        public string Auth { get; set; } = string.Empty;
        public string? Client { get; set; }
    }
}
