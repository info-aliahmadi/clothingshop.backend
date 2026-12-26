using System.Globalization;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel;

namespace Hydra.Order.Api.Service.Invoice
{
    /// <summary>
    /// Localized copy for order invoice PDFs (en / fa / ar).
    /// </summary>
    public sealed class OrderInvoicePdfStrings
    {
        public string Culture { get; init; } = "en";
        public bool IsRtl { get; init; }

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
        public string GrandTotal { get; init; } = "Total";
        public string ThankYou { get; init; } = $"Thank you for shopping at {DefaultSetting.SHOP_NAME_EN}";
        public string Page { get; init; } = "Page";
        public string UtcSuffix { get; init; } = "UTC";

        public IReadOnlyDictionary<string, string> OrderStatuses { get; init; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, string> PaymentStatuses { get; init; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, string> PaymentMethods { get; init; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string LocalizeOrderStatus(OrderStatus status) =>
            OrderStatuses.TryGetValue(status.ToString(), out var label) ? label : status.ToString();

        public string LocalizePaymentStatus(PaymentStatus status) =>
            PaymentStatuses.TryGetValue(status.ToString(), out var label) ? label : status.ToString();

        public string LocalizePaymentMethod(PaymentMethod method) =>
            PaymentMethods.TryGetValue(method.ToString(), out var label) ? label : method.ToString();

        public static OrderInvoicePdfStrings For(string? cultureName = null)
        {
            var name = string.IsNullOrWhiteSpace(cultureName)
                ? CultureInfo.CurrentUICulture.Name
                : cultureName;

            var twoLetter = name.Length >= 2
                ? name[..2].ToLowerInvariant()
                : "en";

            return twoLetter switch
            {
                "fa" => Farsi(),
                "ar" => Arabic(),
                _ => English(),
            };
        }

        public static OrderInvoicePdfStrings English() => new()
        {
            Culture = "en",
            IsRtl = false,
            BrandName = DefaultSetting.SHOP_NAME_EN,
            Title = "Invoice",
            OrderNumber = "Order #",
            Date = "Date",
            Status = "Status",
            Payment = "Payment",
            Reference = "Ref",
            BillTo = "Bill to",
            Product = "Product",
            Quantity = "Qty",
            UnitPrice = "Unit",
            Discount = "Discount",
            LineTotal = "Total",
            Subtotal = "Subtotal",
            Shipping = "Shipping",
            Tax = "Tax",
            GrandTotal = "Total",
            ThankYou = $"Thank you for shopping at {DefaultSetting.SHOP_NAME_EN}",
            Page = "Page",
            UtcSuffix = "UTC",
            OrderStatuses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pending"] = "Pending",
                ["Processing"] = "Processing",
                ["Complete"] = "Complete",
                ["Cancelled"] = "Cancelled",
            },
            PaymentStatuses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pending"] = "Pending",
                ["Authorized"] = "Authorized",
                ["Paid"] = "Paid",
                ["Failed"] = "Failed",
                ["PartiallyRefunded"] = "Partially Refunded",
                ["Refunded"] = "Refunded",
                ["Voided"] = "Voided",
            },
            PaymentMethods = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["CreditCard"] = "Online Payment",
                ["PayPal"] = "PayPal",
                ["BankTransfer"] = "Bank Transfer",
                ["CashOnDelivery"] = "Cash on Delivery",
            },
        };

        public static OrderInvoicePdfStrings Farsi() => new()
        {
            Culture = "fa",
            IsRtl = true,
            BrandName = DefaultSetting.SHOP_NAME_FA,
            Title = "فاکتور",
            OrderNumber = "شماره سفارش",
            Date = "تاریخ",
            Status = "وضعیت",
            Payment = "پرداخت",
            Reference = "کد پیگیری",
            BillTo = "صورتحساب به",
            Product = "محصول",
            Quantity = "تعداد",
            UnitPrice = "قیمت واحد",
            Discount = "تخفیف",
            LineTotal = "جمع",
            Subtotal = "جمع جزء",
            Shipping = "هزینه ارسال",
            Tax = "مالیات",
            GrandTotal = "مبلغ نهایی",
            ThankYou = $"از خرید شما در {DefaultSetting.SHOP_NAME_FA} سپاسگزاریم",
            Page = "صفحه",
            UtcSuffix = "UTC",
            OrderStatuses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pending"] = "در انتظار",
                ["Processing"] = "در حال پردازش",
                ["Complete"] = "تکمیل‌شده",
                ["Cancelled"] = "لغو شده",
            },
            PaymentStatuses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pending"] = "در انتظار پرداخت",
                ["Authorized"] = "تأیید شده",
                ["Paid"] = "پرداخت‌شده",
                ["Failed"] = "ناموفق",
                ["PartiallyRefunded"] = "بازپرداخت جزئی",
                ["Refunded"] = "بازپرداخت‌شده",
                ["Voided"] = "باطل شده",
            },
            PaymentMethods = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["CreditCard"] = "پرداخت آنلاین",
                ["PayPal"] = "پی‌پال",
                ["BankTransfer"] = "کارت به کارت",
                ["CashOnDelivery"] = "پرداخت در محل",
            },
        };

        public static OrderInvoicePdfStrings Arabic() => new()
        {
            Culture = "ar",
            IsRtl = true,
            BrandName = DefaultSetting.SHOP_NAME_AR,
            Title = "فاتورة",
            OrderNumber = "رقم الطلب",
            Date = "التاريخ",
            Status = "الحالة",
            Payment = "الدفع",
            Reference = "مرجع",
            BillTo = "فاتورة إلى",
            Product = "المنتج",
            Quantity = "الكمية",
            UnitPrice = "سعر الوحدة",
            Discount = "الخصم",
            LineTotal = "الإجمالي",
            Subtotal = "المجموع الفرعي",
            Shipping = "الشحن",
            Tax = "الضريبة",
            GrandTotal = "الإجمالي النهائي",
            ThankYou = $"شكرًا لتسوقك من {DefaultSetting.SHOP_NAME_AR}",
            Page = "صفحة",
            UtcSuffix = "UTC",
            OrderStatuses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pending"] = "قيد الانتظار",
                ["Processing"] = "قيد المعالجة",
                ["Complete"] = "مكتمل",
                ["Cancelled"] = "ملغى",
            },
            PaymentStatuses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pending"] = "في انتظار الدفع",
                ["Authorized"] = "مُصرّح",
                ["Paid"] = "مدفوع",
                ["Failed"] = "فشل",
                ["PartiallyRefunded"] = "استرداد جزئي",
                ["Refunded"] = "مسترد",
                ["Voided"] = "ملغى",
            },
            PaymentMethods = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["CreditCard"] = "الدفع الإلكتروني",
                ["PayPal"] = "باي بال",
                ["BankTransfer"] = "تحويل بنكي",
                ["CashOnDelivery"] = "الدفع عند الاستلام",
            },
        };
    }
}
