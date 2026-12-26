using System.Globalization;
using Hydra.Kernel;
using Hydra.Kernel.Enums;
using Hydra.Kernel.Localization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hydra.Order.Api.Service.Invoice
{
    /// <summary>
    /// Branded invoice PDF shell (storefront palette), parallel to <see cref="Infrastructure.Notification.Email.Service.EmailLayoutTemplate"/>.
    /// </summary>
    public static class OrderInvoicePdfTemplate
    {
        // Storefront / ecommerce palette (same as EmailLayoutTemplate)
        private static readonly Color Bg = Color.FromHex("#F0F9FF");
        private static readonly Color Card = Colors.White;
        private static readonly Color Border = Color.FromHex("#DBEAFE");
        private static readonly Color TextPrimary = Color.FromHex("#0F2B7C");
        private static readonly Color TextSecondary = Color.FromHex("#334155");
        private static readonly Color TextMuted = Color.FromHex("#94A3B8");
        private static readonly Color Primary = Color.FromHex("#2563EB");
        private static readonly Color Teal = Color.FromHex("#00A99D");
        private static readonly Color Amber = Color.FromHex("#FFD600");
        private static readonly Color Purple = Color.FromHex("#b263da");
        private static readonly Color Rose = Color.FromHex("#E91E63");

        public static byte[] Render(OrderInvoiceData data, OrderInvoicePdfLabels labels)
        {
            var isRtl = CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;
            // Bundled Unicode font (see OrderInvoicePdfBuilder) — system Tahoma/Segoe UI
            // often look fine on desktop but garble Persian/Arabic on mobile PDF viewers.
            var font = OrderInvoicePdfBuilder.InvoiceFontFamily;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(36);
                    page.PageColor(Bg);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(font).FontColor(TextSecondary));

                    if (isRtl)
                        page.ContentFromRightToLeft();

                    page.Header().Element(header => ComposeHeader(header, data, labels));
                    page.Content().PaddingVertical(12).Element(content => ComposeBody(content, data, labels));
                    page.Footer().Element(footer => ComposeFooter(footer, labels));
                });
            });

            return document.GeneratePdf();
        }

        private static void ComposeHeader(IContainer container, OrderInvoiceData data, OrderInvoicePdfLabels labels)
        {
            container.Background(Card).Border(1).BorderColor(Border).Column(col =>
            {
                col.Item().Row(stripe =>
                {
                    stripe.RelativeItem().Height(6).Background(Primary);
                    stripe.RelativeItem().Height(6).Background(Teal);
                    stripe.RelativeItem().Height(6).Background(Amber);
                    stripe.RelativeItem().Height(6).Background(Rose);
                });

                col.Item().Padding(20).Row(row =>
                {
                    row.RelativeItem().AlignMiddle().Column(brand =>
                    {
                        if (data.LogoBytes is { Length: > 0 })
                            brand.Item().MaxWidth(200).Image(data.LogoBytes).FitWidth();
                        else
                            brand.Item().Text(labels.BrandName).FontSize(22).Bold().FontColor(TextPrimary);
                    });

                    row.ConstantItem(120).AlignRight().AlignMiddle()
                        .Text(labels.Title).FontSize(14).SemiBold().FontColor(Primary);
                });
            });
        }

        private static void ComposeBody(IContainer container, OrderInvoiceData data, OrderInvoicePdfLabels labels)
        {
            container.Background(Card).Border(1).BorderColor(Border).Padding(20).Column(col =>
            {
                col.Spacing(12);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(3);
                        c.Item().Text($"{labels.OrderNumber}: {data.OrderId}").SemiBold().FontColor(TextPrimary);
                        c.Item().Text($"{labels.Date}: {FormatInvoiceDate(data.CreatedOnUtc)}");
                        c.Item().Text($"{labels.Status}: {labels.OrderStatus}");
                        c.Item().Text($"{labels.Payment}: {labels.PaymentStatus} ({labels.PaymentMethod})");
                        if (data.StoreCreditAmount > 0)
                        {
                            var creditNote = data.StoreCreditAmount >= data.FinalPrice
                                ? labels.PaidFullyWithStoreCredit
                                : labels.PaidPartlyWithStoreCredit;
                            c.Item().Text($"{creditNote}: {FormatMoney(data.StoreCreditAmount, data.Currency)}")
                                .FontColor(Teal);
                        }
                        if (!string.IsNullOrWhiteSpace(data.PaymentTrackingCode))
                            c.Item().Text($"{labels.Reference}: {data.PaymentTrackingCode}");
                    });

                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(3);
                        c.Item().Text(labels.BillTo).SemiBold().FontColor(TextPrimary);
                        c.Item().Text(data.CustomerName ?? "-");
                        if (!string.IsNullOrWhiteSpace(data.CustomerEmail))
                            c.Item().Text(data.CustomerEmail);
                        if (!string.IsNullOrWhiteSpace(data.CustomerPhone))
                            c.Item().Text(data.CustomerPhone);
                        if (!string.IsNullOrWhiteSpace(data.AddressSnapshot))
                            c.Item().PaddingTop(4).Text(data.AddressSnapshot);
                    });
                });

                col.Item().PaddingTop(4).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(4);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCell).Text(labels.Product);
                        header.Cell().Element(HeaderCell).AlignRight().Text(labels.Quantity);
                        header.Cell().Element(HeaderCell).AlignRight().Text(labels.UnitPrice);
                        header.Cell().Element(HeaderCell).AlignRight().Text(labels.Discount);
                        header.Cell().Element(HeaderCell).AlignRight().Text(labels.LineTotal);
                    });

                    foreach (var item in data.Items)
                    {
                        table.Cell().Element(BodyCell).Text(item.ProductName);
                        table.Cell().Element(BodyCell).AlignRight().Text(item.Quantity.ToString());
                        table.Cell().Element(BodyCell).AlignRight().Text(FormatMoney(item.UnitPrice, data.Currency));
                        table.Cell().Element(BodyCell).AlignRight().Text(FormatMoney(item.DiscountAmount, data.Currency));
                        table.Cell().Element(BodyCell).AlignRight().Text(FormatMoney(item.TotalPrice, data.Currency));
                    }
                });

                col.Item().AlignRight().Width(240).Column(summary =>
                {
                    summary.Spacing(4);
                    summary.Item().Row(r =>
                    {
                        r.RelativeItem().Text(labels.Subtotal);
                        r.ConstantItem(110).AlignRight().Text(FormatMoney(data.TotalAmount, data.Currency));
                    });
                    if (data.DiscountAmount > 0)
                    {
                        summary.Item().Row(r =>
                        {
                            r.RelativeItem().Text(labels.Discount);
                            r.ConstantItem(110).AlignRight().Text($"- {FormatMoney(data.DiscountAmount, data.Currency)}");
                        });
                    }
                    if (data.ShippingAmount > 0)
                    {
                        summary.Item().Row(r =>
                        {
                            r.RelativeItem().Text(labels.Shipping);
                            r.ConstantItem(110).AlignRight().Text(FormatMoney(data.ShippingAmount, data.Currency));
                        });
                    }
                    if (data.GiftWrap)
                    {
                        summary.Item().Row(r =>
                        {
                            r.RelativeItem().Text(labels.GiftWrap);
                            r.ConstantItem(110).AlignRight().Text(
                                data.GiftWrapAmount > 0
                                    ? FormatMoney(data.GiftWrapAmount, data.Currency)
                                    : labels.GiftWrapFree);
                        });
                    }
                    if (data.TaxAmount > 0)
                    {
                        summary.Item().Row(r =>
                        {
                            r.RelativeItem().Text(labels.Tax);
                            r.ConstantItem(110).AlignRight().Text(FormatMoney(data.TaxAmount, data.Currency));
                        });
                    }
                    summary.Item().PaddingTop(4).LineHorizontal(1).LineColor(Border);
                    summary.Item().Row(r =>
                    {
                        r.RelativeItem().Text(labels.GrandTotal).Bold().FontSize(12).FontColor(TextPrimary);
                        r.ConstantItem(110).AlignRight().Text(FormatMoney(data.FinalPrice, data.Currency)).Bold().FontSize(12).FontColor(TextPrimary);
                    });
                    if (data.StoreCreditAmount > 0)
                    {
                        summary.Item().Row(r =>
                        {
                            r.RelativeItem().Text(labels.StoreCredit).FontColor(Teal);
                            r.ConstantItem(110).AlignRight().Text($"- {FormatMoney(data.StoreCreditAmount, data.Currency)}").FontColor(Teal);
                        });
                        var gatewayPaid = Math.Max(0, data.FinalPrice - data.StoreCreditAmount);
                        if (gatewayPaid > 0)
                        {
                            summary.Item().Row(r =>
                            {
                                r.RelativeItem().Text(labels.GatewayPaid).SemiBold();
                                r.ConstantItem(110).AlignRight().Text(FormatMoney(gatewayPaid, data.Currency)).SemiBold();
                            });
                        }
                    }
                });
            });
        }

        private static void ComposeFooter(IContainer container, OrderInvoicePdfLabels labels)
        {
            container.Column(col =>
            {
                col.Item().Background(Card).Border(1).BorderColor(Border).Padding(12).AlignCenter().Text(text =>
                {
                    text.Span(labels.ThankYou).FontColor(TextMuted).FontSize(9);
                    text.Span("  ·  ").FontColor(TextMuted).FontSize(9);
                    text.Span(labels.Page).FontColor(TextMuted).FontSize(9);
                    text.Span(" ");
                    text.CurrentPageNumber().FontColor(TextMuted).FontSize(9);
                    text.Span(" / ");
                    text.TotalPages().FontColor(TextMuted).FontSize(9);
                });

                col.Item().Row(stripe =>
                {
                    stripe.RelativeItem().Height(4).Background(Purple);
                    stripe.RelativeItem().Height(4).Background(Amber);
                    stripe.RelativeItem().Height(4).Background(Teal);
                    stripe.RelativeItem().Height(4).Background(Primary);
                });
            });
        }

        private static IContainer HeaderCell(IContainer container) =>
            container
                .DefaultTextStyle(x => x.SemiBold().FontColor(TextPrimary))
                .Background(Bg)
                .PaddingVertical(8)
                .PaddingHorizontal(6)
                .BorderBottom(1)
                .BorderColor(Border);

        private static IContainer BodyCell(IContainer container) =>
            container
                .PaddingVertical(6)
                .PaddingHorizontal(6)
                .BorderBottom(0.5f)
                .BorderColor(Border);

        private static string FormatMoney(decimal amount, CurrencyType currency)
        {
            var symbol = currency switch
            {
                CurrencyType.Toman => "تومان",
                CurrencyType.Rial => "ریال",
                CurrencyType.Dollar => "USD",
                CurrencyType.Euro => "EUR",
                CurrencyType.Dinar => "IQD",
                _ => currency.ToString()
            };
            return $"{amount:N0} {symbol}";
        }

        private static string FormatInvoiceDate(DateTime createdOnUtc)
        {
            var isPersian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                .Equals("fa", StringComparison.OrdinalIgnoreCase);

            if (isPersian)
                return DatetimeConverter.GetPersianDatetime(createdOnUtc);

            return $"{createdOnUtc:yyyy-MM-dd HH:mm} UTC";
        }
    }

    public sealed class OrderInvoicePdfLabels
    {
        public string BrandName { get; init; } = DefaultSetting.SHOP_NAME_EN;
        public string Title { get; init; } = "Invoice";
        public string OrderNumber { get; init; } = "Order #";
        public string Date { get; init; } = "Date";
        public string Status { get; init; } = "Status";
        public string Payment { get; init; } = "Payment";
        public string Reference { get; init; } = "Ref";
        public string BillTo { get; init; } = "Bill to";
        public string Product { get; init; } = "Product";
        public string Quantity { get; init; } = "Qty";
        public string UnitPrice { get; init; } = "Unit";
        public string Discount { get; init; } = "Discount";
        public string LineTotal { get; init; } = "Total";
        public string Subtotal { get; init; } = "Subtotal";
        public string Shipping { get; init; } = "Shipping";
        public string Tax { get; init; } = "Tax";
        public string GiftWrap { get; init; } = "Gift wrap";
        public string GiftWrapFree { get; init; } = "Free";
        public string GrandTotal { get; init; } = "Total";
        public string StoreCredit { get; init; } = "Store credit";
        public string GatewayPaid { get; init; } = "Paid online";
        public string PaidFullyWithStoreCredit { get; init; } = "Paid fully with store credit";
        public string PaidPartlyWithStoreCredit { get; init; } = "Partially paid with store credit";
        public string ThankYou { get; init; } = $"Thank you for shopping at {DefaultSetting.SHOP_NAME_EN}";
        public string Page { get; init; } = "Page";
        public string OrderStatus { get; init; } = string.Empty;
        public string PaymentStatus { get; init; } = string.Empty;
        public string PaymentMethod { get; init; } = string.Empty;
    }
}
