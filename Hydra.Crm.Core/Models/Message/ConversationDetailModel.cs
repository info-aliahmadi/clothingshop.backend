namespace Hydra.Crm.Core.Models.Message
{
    public record ConversationDetailModel
    {
        public ConversationModel Conversation { get; set; } = new();

        public List<ConversationMessageModel> Messages { get; set; } = new();
    }
}
