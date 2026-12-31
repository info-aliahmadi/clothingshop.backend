using Hydra.Ecommerce.Core.Enums;
using Hydra.FileStorage.Core.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Order.Core.Models.Return
{
    public class OrderReturnItemRequest
    {
        public int OrderItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class CreateOrderReturnRequest
    {
        public int OrderId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? CustomerNote { get; set; }
        public List<OrderReturnItemRequest> Items { get; set; } = new();
    }

    public class ApproveOrderReturnRequest
    {
        public int ReturnId { get; set; }
        /// <summary>Optional; when null, uses RequestedAmount. Must be ≤ RequestedAmount.</summary>
        public decimal? ApprovedAmount { get; set; }
        public string? AdminNote { get; set; }
    }

    public class RejectOrderReturnRequest
    {
        public int ReturnId { get; set; }
        public string? AdminNote { get; set; }
    }

    public class OrderReturnItemModel
    {
        public int Id { get; set; }
        public int OrderItemId { get; set; }
        public int ProductVariantId { get; set; }
        public string? ProductName { get; set; }
        public FileUploadModel? ProductImagePreview { get; set; }
        public int Quantity { get; set; }
        public decimal UnitRefundAmount { get; set; }
        public decimal LineRefundAmount => Math.Round(UnitRefundAmount * Quantity, 0, MidpointRounding.AwayFromZero);
    }

    public class OrderReturnRequestModel
    {
        public Hydra.Kernel.Enums.CurrencyType CurrencyType { get; set; }
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public string? UserAvatar { get; set; }
        public OrderReturnStatus Status { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? CustomerNote { get; set; }
        public string? AdminNote { get; set; }
        public decimal RequestedAmount { get; set; }
        public decimal ApprovedAmount { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public DateTime? ProcessedOnUtc { get; set; }
        public List<OrderReturnItemModel> Items { get; set; } = new();
    }
}
