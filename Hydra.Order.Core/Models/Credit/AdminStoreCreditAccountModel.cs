using Hydra.Kernel.Enums;
namespace Hydra.Order.Core.Models.Credit
{
    /// <summary>Admin wallet list row (one account per user in the shop currency).</summary>
    public class AdminStoreCreditAccountListModel
    {
        public int AccountId { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public string? UserAvatar { get; set; }
        public CurrencyType CurrencyType { get; set; }
        public decimal AvailableBalance { get; set; }
        public decimal ReservedBalance { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public DateTime UpdatedOnUtc { get; set; }
    }

    /// <summary>Admin wallet detail: balance, ledger, and top-ups.</summary>
    public class AdminStoreCreditAccountModel
    {
        public int? AccountId { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public string? UserAvatar { get; set; }
        public CurrencyType CurrencyType { get; set; }
        public decimal AvailableBalance { get; set; }
        public decimal ReservedBalance { get; set; }
        public DateTime? CreatedOnUtc { get; set; }
        public DateTime? UpdatedOnUtc { get; set; }
        public List<StoreCreditTransactionModel> Transactions { get; set; } = new();
        public List<AdminCreditTopUpModel> TopUps { get; set; } = new();
    }
}
