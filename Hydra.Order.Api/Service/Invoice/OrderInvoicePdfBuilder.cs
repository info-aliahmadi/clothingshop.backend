using Hydra.Kernel.Setting.Models;
using System.Globalization;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;
using Hydra.Kernel.Resources;
using Microsoft.Extensions.Localization;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Hydra.Order.Api.Service.Invoice
{
    /// <summary>
    /// Builds an order invoice PDF (QuestPDF) using <see cref="OrderInvoicePdfTemplate"/> and SharedResource translations.
    /// </summary>
    public static class OrderInvoicePdfBuilder
    {
        /// <summary>Family name from Vazirmatn TTF name tables — covers Persian/Arabic + Latin.</summary>
        public const string InvoiceFontFamily = "Vazirmatn";

        private static readonly object FontInitLock = new();
        private static bool _fontsRegistered;

        public static byte[] Build(OrderInvoiceData data, IStringLocalizer<SharedResource> localizer, ShopOptions shop)
        {
            QuestPDF.Settings.License = LicenseType.Community;
            EnsureFontsRegistered();
            var labels = ResolveLabels(data, localizer, shop);
            return OrderInvoicePdfTemplate.Render(data, labels);
        }

        /// <summary>
        /// Registers Vazirmatn TTFs from Hydra.Web/Fonts (copied to output) so glyphs are
        /// subset-embedded in the PDF. System fonts like Tahoma/Segoe UI often render on
        /// desktop but fail on mobile PDF viewers.
        /// </summary>
        private static void EnsureFontsRegistered()
        {
            if (_fontsRegistered)
                return;

            lock (FontInitLock)
            {
                if (_fontsRegistered)
                    return;

                var fontsDir = Path.Combine(AppContext.BaseDirectory, "Fonts");
                if (!Directory.Exists(fontsDir))
                {
                    throw new DirectoryNotFoundException(
                        $"Invoice fonts folder not found at '{fontsDir}'. Ensure Hydra.Web/Fonts Vazirmatn TTFs are copied to output.");
                }

                var fontFiles = Directory.GetFiles(fontsDir, "Vazirmatn-*.ttf");
                if (fontFiles.Length == 0)
                {
                    throw new FileNotFoundException(
                        $"No Vazirmatn-*.ttf files found in '{fontsDir}'.");
                }

                foreach (var fontPath in fontFiles)
                {
                    using var stream = File.OpenRead(fontPath);
                    FontManager.RegisterFont(stream);
                }

                _fontsRegistered = true;
            }
        }

        private static OrderInvoicePdfLabels ResolveLabels(OrderInvoiceData data, IStringLocalizer<SharedResource> localizer, ShopOptions shop)
        {
            var brand = shop.Name;
            return new OrderInvoicePdfLabels
            {
                BrandName = brand,
                Title = localizer["InvoiceTitle"],
                OrderNumber = localizer["InvoiceOrderNumber"],
                Date = localizer["InvoiceDate"],
                Status = localizer["InvoiceStatus"],
                Payment = localizer["InvoicePayment"],
                Reference = localizer["InvoiceReference"],
                BillTo = localizer["InvoiceBillTo"],
                Product = localizer["InvoiceProduct"],
                Quantity = localizer["InvoiceQuantity"],
                UnitPrice = localizer["InvoiceUnitPrice"],
                Discount = localizer["InvoiceDiscount"],
                LineTotal = localizer["InvoiceLineTotal"],
                Subtotal = localizer["InvoiceSubtotal"],
                Shipping = localizer["InvoiceShipping"],
                Tax = localizer["InvoiceTax"],
                GiftWrap = localizer["InvoiceGiftWrap"],
                GiftWrapFree = localizer["InvoiceGiftWrapFree"],
                GrandTotal = localizer["InvoiceGrandTotal"],
                StoreCredit = localizer["InvoiceStoreCredit"],
                GatewayPaid = localizer["InvoiceGatewayPaid"],
                PaidFullyWithStoreCredit = localizer["InvoicePaidFullyWithStoreCredit"],
                PaidPartlyWithStoreCredit = localizer["InvoicePaidPartlyWithStoreCredit"],
                ThankYou = localizer["InvoiceThankYou", brand],
                Page = localizer["InvoicePage"],
                OrderStatus = localizer[$"OrderStatus_{data.OrderStatus}"],
                PaymentStatus = localizer[$"PaymentStatus_{data.PaymentStatus}"],
                // Print the original processor alongside the localized payment method.
                PaymentMethod = localizer[$"PaymentMethod_{data.PaymentMethod}"].Value +
                    (data.PaymentProvider is { } provider ? $" ({provider})" : string.Empty),
            };
        }
    }

    public sealed class OrderInvoiceData
    {
        public int OrderId { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public OrderStatus OrderStatus { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public PaymentProvider? PaymentProvider { get; set; }
        public string? PaymentTrackingCode { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }
        public string? AddressSnapshot { get; set; }
        public CurrencyType Currency { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal ShippingAmount { get; set; }
        public bool GiftWrap { get; set; }
        public decimal GiftWrapAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal FinalPrice { get; set; }
        /// <summary>Wallet tender applied to this order (0 if none).</summary>
        public decimal StoreCreditAmount { get; set; }
        public List<OrderInvoiceLine> Items { get; set; } = new();

        /// <summary>Brand logo from Hydra.Web/images/clothshop.png</summary>
        public byte[]? LogoBytes { get; set; }
    }

    public sealed class OrderInvoiceLine
    {
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalPrice { get; set; }
    }
}
