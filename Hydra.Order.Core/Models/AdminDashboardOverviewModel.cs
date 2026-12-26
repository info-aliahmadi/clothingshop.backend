using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models
{
    public class AdminDashboardOverviewModel
    {
        public int TotalProducts { get; set; }
        public int TotalUsers { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalSales { get; set; }

        public decimal ProductsChangePercent { get; set; }
        public decimal UsersChangePercent { get; set; }
        public decimal OrdersChangePercent { get; set; }
        public decimal SalesChangePercent { get; set; }

        public int ExtraProductsThisYear { get; set; }
        public int ExtraUsersThisYear { get; set; }
        public int ExtraOrdersThisYear { get; set; }
        public decimal ExtraSalesThisYear { get; set; }

        public decimal ThisWeekSales { get; set; }
        public CurrencyType DefaultCurrencyType { get; set; }

        public List<DashboardSeriesPointModel> OrdersByDay { get; set; } = new();
        public List<DashboardSeriesPointModel> SalesByDay { get; set; } = new();
        public List<DashboardSeriesPointModel> OrdersByMonth { get; set; } = new();
        public List<DashboardSeriesPointModel> SalesByMonth { get; set; } = new();

        /// <summary>Non-deleted order counts grouped by <see cref="OrderStatus"/>.</summary>
        public List<DashboardBreakdownPointModel> OrdersByStatus { get; set; } = new();
        /// <summary>Successful payment amount sums grouped by <see cref="PaymentPurpose"/>.</summary>
        public List<DashboardBreakdownPointModel> PaymentsByPurpose { get; set; } = new();
        /// <summary>Top products by paid order-line total over the last 30 days.</summary>
        public List<DashboardTopProductPointModel> TopProductsBySales { get; set; } = new();

        /// <summary>Latest paid (successful) orders for the dashboard table.</summary>
        public List<AdminDashboardRecentOrderModel> RecentPaidOrders { get; set; } = new();
        /// <summary>Latest orders of any payment status (including failed).</summary>
        public List<AdminDashboardRecentOrderModel> RecentOrders { get; set; } = new();
        public List<AdminDashboardRecentPaymentModel> RecentPayments { get; set; } = new();
    }

    public class DashboardSeriesPointModel
    {
        public string Label { get; set; } = string.Empty;
        /// <summary>UTC date for the bucket (day or month start). Client localizes the label.</summary>
        public DateTime? Date { get; set; }
        public decimal Value { get; set; }
    }

    public class DashboardBreakdownPointModel
    {
        /// <summary>Stable machine key (enum name) for client-side i18n.</summary>
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }

    public class DashboardTopProductPointModel
    {
        public int ProductId { get; set; }
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }

    public class AdminDashboardRecentOrderModel
    {
        public int Id { get; set; }
        public string? UserName { get; set; }
        public OrderStatus OrderStatusId { get; set; }
        public PaymentStatus PaymentStatusId { get; set; }
        public decimal FinalPrice { get; set; }
        public CurrencyType UserCurrencyType { get; set; }
        public DateTime CreatedOnUtc { get; set; }
    }

    public class AdminDashboardRecentPaymentModel
    {
        public int Id { get; set; }
        public int? OrderId { get; set; }
        public PaymentPurpose Purpose { get; set; }
        public decimal Amount { get; set; }
        public PaymentStatus? Status { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public DateTime? PaymentDateUtc { get; set; }
    }
}
