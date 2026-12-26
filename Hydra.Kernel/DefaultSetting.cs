using Hydra.Kernel.Enums;

namespace Hydra.Kernel
{
    public static class DefaultSetting
    {
        public const CurrencyType DEFAULT_CURRENCY = CurrencyType.Toman;
        public const string DEFAULT_CURRENCY_PAYMENT = "IRT"; // تومان IRT | ریال IRR   
        public const LanguageType DEFAULT_LANGUAGE = LanguageType.Persian; // en | ar | fa
        public const MeasureType DEFAULT_MEASURE = MeasureType.Number;
        public const ThemeType DEFAULT_THEME = ThemeType.Light; // dark | light
        public const int DEFAULT_COUNTRY = 100;
        public const int DEFAULT_SHIPPING_COST = 100_000;
        public const int FREE_SHIPPING_THRESHOLD = 2_000_000;
        /// <summary>
        /// Unpaid Pending orders older than this are auto-cancelled (releases reserved stock).
        /// </summary>
        public const int UNPAID_ORDER_EXPIRY_MINUTES = 30;

        /// <summary>
        /// Carts with no update for at least this many hours are eligible for abandoned-cart recovery
        /// (logged-in users only; server-side ShoppingCartItem).
        /// </summary>
        public const int ABANDONED_CART_DELAY_HOURS = 24;

        /// <summary>Max recovery reminders per abandoned-cart cycle (same cart fingerprint).</summary>
        public const int ABANDONED_CART_MAX_REMINDERS = 1;

        /// <summary>Minimum hours between reminders in the same abandoned-cart cycle.</summary>
        public const int ABANDONED_CART_REMINDER_INTERVAL_HOURS = 48;
        public const int DEFAULT_SUBSCRIBE_LABEL = 1;
        public const bool AUTO_APPROVE_REVIEW = true;

        /// <summary>Minimum gift card face value / credit top-up (Toman).</summary>
        public const decimal GIFT_CARD_MIN_AMOUNT = 50_000m;

        /// <summary>Maximum gift card face value / credit top-up (Toman).</summary>
        public const decimal GIFT_CARD_MAX_AMOUNT = 50_000_000m;

        /// <summary>Same limits for wallet top-up by direct payment.</summary>
        public const decimal CREDIT_TOPUP_MIN_AMOUNT = GIFT_CARD_MIN_AMOUNT;
        public const decimal CREDIT_TOPUP_MAX_AMOUNT = GIFT_CARD_MAX_AMOUNT;

        /// <summary>Gift cards expire this many months after purchase (0 = never).</summary>
        public const int GIFT_CARD_EXPIRY_MONTHS = 24;

        /// <summary>
        /// Gift-wrap fee (Toman) when <see cref="GIFT_WRAP_CHARGE_ENABLED"/> is true.
        /// Currently unused for totals while charging is off (wrap stays free).
        /// </summary>
        public const decimal GIFT_WRAP_AMOUNT = 10_000m;

        /// <summary>
        /// When false, gift wrap is free. Set true later to charge <see cref="GIFT_WRAP_AMOUNT"/>.
        /// </summary>
        public const bool GIFT_WRAP_CHARGE_ENABLED = true;

        /// <summary>Minimum manual cash withdrawal from store credit (Toman).</summary>
        public const decimal CREDIT_WITHDRAWAL_MIN_AMOUNT = CREDIT_TOPUP_MIN_AMOUNT;

        /// <summary>Maximum manual cash withdrawal from store credit (Toman).</summary>
        public const decimal CREDIT_WITHDRAWAL_MAX_AMOUNT = CREDIT_TOPUP_MAX_AMOUNT;

        /// <summary>Shop brand name (Latin) — single source of truth for code-side strings.</summary>
        public const string SHOP_NAME_EN = "ClothShop";

        /// <summary>Shop brand name (Persian).</summary>
        public const string SHOP_NAME_FA = "کلات‌شاپ";

        /// <summary>Shop brand name (Arabic).</summary>
        public const string SHOP_NAME_AR = "كلوت شوب";

        /// <summary>Public storefront domain (no scheme). Swap when the new domain goes live.</summary>
        public const string SHOP_DOMAIN = "kidytoy.ir";
    }
}
