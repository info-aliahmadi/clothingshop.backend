using Hydra.Ecommerce.Core.Constants;
using Hydra.Infrastructure.ModuleExtension;
using Hydra.Infrastructure.Security.Extension;
using Hydra.Order.Api.Handler;
using Hydra.Order.Api.Jobs;
using Hydra.Order.Api.Services;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Interfaces.Zarinpal;
using Hydra.Order.Core.Models.Zarinpal;
using Hydra.Payment.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Order.Api.Endpoints
{
    public class OrderModule : IModule
    {
        private const string API_SCHEMA = "/Order";


        public IServiceCollection RegisterModules(IServiceCollection services, IConfiguration configuration)
        {
            // Zarinpal configuration
            services.Configure<ZarinpalOptions>(
                configuration.GetSection("Authentication:Payment:Zarinpal"));
            services.AddScoped<IZarinpalClientService, ZarinpalClientService>();

            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IOrderDiscountService, OrderDiscountService>();
            services.AddScoped<IOrderItemService, OrderItemService>();
            services.AddScoped<IShipmentService, ShipmentService>();
            services.AddScoped<IShipmentItemService, ShipmentItemService>();
            services.AddScoped<IShoppingCartItemService, ShoppingCartItemService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IGiftCardService, GiftCardService>();
            services.AddScoped<ICreditService, CreditService>();
            services.AddScoped<IOrderReturnService, OrderReturnService>();
            services.AddScoped<IAbandonedCartRecoveryService, AbandonedCartRecoveryService>();
            services.AddScoped<HttpClient>();
            services.AddTransient<UnpaidOrderExpiryJob>();
            services.AddTransient<AbandonedCartRecoveryJob>();

            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            // HOME PAGE API'S

            // User-facing shopping cart & wishlist endpoints (authenticated, user operates on own data)
            endpoints.MapGet(API_SCHEMA + "/GetMyCartItems", ShoppingCartItemHandler.GetMyCartItems).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetMyWishlistItems", ShoppingCartItemHandler.GetMyWishlistItems).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetAllMyShoppingItems", ShoppingCartItemHandler.GetAllMyShoppingItems).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/AddToCart", ShoppingCartItemHandler.AddToCart).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/AddToWishlist", ShoppingCartItemHandler.AddToWishlist).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/RemoveFromCart", ShoppingCartItemHandler.RemoveFromCart).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/RemoveFromWishlist", ShoppingCartItemHandler.RemoveFromWishlist).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/ClearCart", ShoppingCartItemHandler.ClearCart).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/ClearWishlist", ShoppingCartItemHandler.ClearWishlist).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/UpdateCartItemQuantity", ShoppingCartItemHandler.UpdateCartItemQuantity).RequireAuthorization();

            // User-facing order endpoints
            endpoints.MapGet(API_SCHEMA + "/GetMyOrders", OrderHandler.GetMyOrders).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetMyOrderById", OrderHandler.GetMyOrderById).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetMyOrderItems", OrderHandler.GetMyOrderItems).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetMyStatistics", OrderHandler.GetMyStatistics).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/CreateOrder", OrderHandler.CreateOrder).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/ConfirmOrder", OrderHandler.ConfirmOrder).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/RetryPayment", OrderHandler.RetryPayment).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/CancelMyOrder", OrderHandler.CancelMyOrder).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/DownloadInvoice", OrderHandler.DownloadInvoice).RequireAuthorization();

            // Order returns (credit wallet on approve)
            endpoints.MapPost(API_SCHEMA + "/CreateReturnRequest", OrderReturnHandler.Create).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetMyReturnRequests", OrderReturnHandler.GetMyList).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetMyReturnRequestById", OrderReturnHandler.GetMyById).RequireAuthorization();
            endpoints.MapPost(API_SCHEMA + "/GetAdminReturnList", OrderReturnHandler.GetAdminList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetAdminReturnById", OrderReturnHandler.GetAdminById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/ApproveReturn", OrderReturnHandler.Approve).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/RejectReturn", OrderReturnHandler.Reject).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);

            // User-facing payment endpoints
            endpoints.MapGet(API_SCHEMA + "/GetMyPayments", PaymentHandler.GetMyPayments).RequireAuthorization();
            endpoints.MapGet(API_SCHEMA + "/GetMyPaymentById", PaymentHandler.GetMyPaymentById).RequireAuthorization();

            // Gift card product (direct payment → code). Separate from CreateOrder.
            const string giftSchema = "/GiftCard";
            endpoints.MapPost(giftSchema + "/Purchase", GiftCardHandler.Purchase).RequireAuthorization();
            endpoints.MapPost(giftSchema + "/ConfirmPurchase", GiftCardHandler.ConfirmPurchase).RequireAuthorization();
            endpoints.MapGet(giftSchema + "/GetMyPurchasedById", GiftCardHandler.GetMyPurchasedById).RequireAuthorization();
            endpoints.MapGet(giftSchema + "/GetMyList", GiftCardHandler.GetMyList).RequireAuthorization();
            endpoints.MapGet(giftSchema + "/GetMyPurchases", GiftCardHandler.GetMyPurchases).RequireAuthorization();
            endpoints.MapGet(giftSchema + "/GetMyPurchaseById", GiftCardHandler.GetMyPurchaseById).RequireAuthorization();
            endpoints.MapGet(giftSchema + "/GetMyActiveCount", GiftCardHandler.GetMyActiveCount).RequireAuthorization();
            endpoints.MapPost(giftSchema + "/GetAdminList", GiftCardHandler.GetAdminList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(giftSchema + "/GetAdminById", GiftCardHandler.GetAdminById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(giftSchema + "/DisableByAdmin", GiftCardHandler.DisableByAdmin).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(giftSchema + "/EnableByAdmin", GiftCardHandler.EnableByAdmin).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);

            // Credit wallet (top-up payment | redeem gift). Separate from CreateOrder.
            const string creditSchema = "/Credit";
            endpoints.MapGet(creditSchema + "/GetBalance", CreditHandler.GetBalance).RequireAuthorization();
            endpoints.MapGet(creditSchema + "/GetTransactions", CreditHandler.GetTransactions).RequireAuthorization();
            endpoints.MapGet(creditSchema + "/GetTopUps", CreditHandler.GetTopUps).RequireAuthorization();
            endpoints.MapGet(creditSchema + "/GetTopUpById", CreditHandler.GetTopUpById).RequireAuthorization();
            endpoints.MapPost(creditSchema + "/CreateTopUp", CreditHandler.CreateTopUp).RequireAuthorization();
            endpoints.MapPost(creditSchema + "/ConfirmTopUp", CreditHandler.ConfirmTopUp).RequireAuthorization();
            endpoints.MapPost(creditSchema + "/RedeemGiftCard", CreditHandler.RedeemGiftCard).RequireAuthorization();
            endpoints.MapPost(creditSchema + "/CreateWithdrawalRequest", CreditHandler.CreateWithdrawal).RequireAuthorization();
            endpoints.MapGet(creditSchema + "/GetMyWithdrawals", CreditHandler.GetMyWithdrawals).RequireAuthorization();
            endpoints.MapGet(creditSchema + "/GetMyWithdrawalById", CreditHandler.GetMyWithdrawalById).RequireAuthorization();
            endpoints.MapPost(creditSchema + "/GetAdminAccountList", CreditHandler.GetAdminAccountList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(creditSchema + "/GetAdminTopUpList", CreditHandler.GetAdminTopUpList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(creditSchema + "/GetAdminTopUpById", CreditHandler.GetAdminTopUpById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(creditSchema + "/GetAdminAccountByUserId", CreditHandler.GetAdminAccountByUserId).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(creditSchema + "/GetAdminWithdrawalList", CreditHandler.GetAdminWithdrawalList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(creditSchema + "/GetAdminWithdrawalById", CreditHandler.GetAdminWithdrawalById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(creditSchema + "/GetAdminUserPaymentAccounts", CreditHandler.GetAdminUserPaymentAccounts).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(creditSchema + "/RejectWithdrawal", CreditHandler.RejectWithdrawal).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(creditSchema + "/MarkWithdrawalPaid", CreditHandler.MarkWithdrawalPaid).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);

            // DASHBOARD API'S
            endpoints.MapGet(API_SCHEMA + "/GetAdminDashboardOverview", OrderHandler.GetAdminDashboardOverview).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/GetOrderList", OrderHandler.GetList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/GetOrderTrashList", OrderHandler.GetTrashList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetOrderById", OrderHandler.GetOrderById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateOrder", OrderHandler.UpdateOrder).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateOrderState", OrderHandler.UpdateOrderState).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeleteOrder", OrderHandler.DeleteOrder).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/RestoreOrder", OrderHandler.RestoreOrder).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/RemoveOrder", OrderHandler.RemoveOrder).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/CancelOrderByAdmin", OrderHandler.CancelOrderByAdmin).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/DownloadAdminInvoice", OrderHandler.DownloadAdminInvoice).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetOrderNotes", OrderHandler.GetOrderNotes).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/AddOrderNote", OrderHandler.AddOrderNote).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);

            endpoints.MapPost(API_SCHEMA + "/GetOrderDiscountList", OrderDiscountHandler.GetList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_DISCOUNT_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetOrderDiscountById", OrderDiscountHandler.GetOrderDiscountById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_DISCOUNT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/AddOrderDiscount", OrderDiscountHandler.AddOrderDiscount).RequirePermission(EcommercePermissionTypes.SALE_ORDER_DISCOUNT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateOrderDiscount", OrderDiscountHandler.UpdateOrderDiscount).RequirePermission(EcommercePermissionTypes.SALE_ORDER_DISCOUNT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeleteOrderDiscount", OrderDiscountHandler.DeleteOrderDiscount).RequirePermission(EcommercePermissionTypes.SALE_ORDER_DISCOUNT_MANAGEMENT);

            endpoints.MapGet(API_SCHEMA + "/GetOrderItemList", OrderItemHandler.GetList).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetOrderItemById", OrderItemHandler.GetOrderItemById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/AddOrderItem", OrderItemHandler.AddOrderItem).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateOrderItem", OrderItemHandler.UpdateOrderItem).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeleteOrderItem", OrderItemHandler.DeleteOrderItem).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);


            endpoints.MapPost(API_SCHEMA + "/AddShipment", ShipmentHandler.AddShipment).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);

            endpoints.MapPost(API_SCHEMA + "/GetShipmentList", ShipmentHandler.GetList).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetShipmentById", ShipmentHandler.GetShipmentById).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateShipment", ShipmentHandler.UpdateShipment).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeleteShipment", ShipmentHandler.DeleteShipment).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);

            endpoints.MapPost(API_SCHEMA + "/GetShipmentItemList", ShipmentItemHandler.GetList).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetShipmentItemById", ShipmentItemHandler.GetShipmentItemById).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/AddShipmentItem", ShipmentItemHandler.AddShipmentItem).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateShipmentItem", ShipmentItemHandler.UpdateShipmentItem).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeleteShipmentItem", ShipmentItemHandler.DeleteShipmentItem).RequirePermission(EcommercePermissionTypes.SALE_SHIPMENT_MANAGEMENT);


            endpoints.MapPost(API_SCHEMA + "/GetShoppingCartItemList", ShoppingCartItemHandler.GetList).RequirePermission(EcommercePermissionTypes.SALE_SHOPPING_CART_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetShoppingCartItemById", ShoppingCartItemHandler.GetShoppingCartItemById).RequirePermission(EcommercePermissionTypes.SALE_SHOPPING_CART_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/AddShoppingCartItem", ShoppingCartItemHandler.AddShoppingCartItem).RequirePermission(EcommercePermissionTypes.SALE_SHOPPING_CART_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateShoppingCartItem", ShoppingCartItemHandler.UpdateShoppingCartItem).RequirePermission(EcommercePermissionTypes.SALE_SHOPPING_CART_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeleteShoppingCartItem", ShoppingCartItemHandler.DeleteShoppingCartItem).RequirePermission(EcommercePermissionTypes.SALE_SHOPPING_CART_MANAGEMENT);


            endpoints.MapGet(API_SCHEMA + "/GetOrderPaymentById", PaymentHandler.GetOrderPaymentById).RequirePermission(EcommercePermissionTypes.SALE_ORDER_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/GetPaymentList", PaymentHandler.GetList).RequirePermission(EcommercePermissionTypes.SALE_PAYMENT_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetPaymentById", PaymentHandler.GetPaymentById).RequirePermission(EcommercePermissionTypes.SALE_PAYMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/AddPayment", PaymentHandler.AddPayment).RequirePermission(EcommercePermissionTypes.SALE_PAYMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdatePayment", PaymentHandler.UpdatePayment).RequirePermission(EcommercePermissionTypes.SALE_PAYMENT_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeletePayment", PaymentHandler.DeletePayment).RequirePermission(EcommercePermissionTypes.SALE_PAYMENT_MANAGEMENT);



            return endpoints;
        }

    }
}