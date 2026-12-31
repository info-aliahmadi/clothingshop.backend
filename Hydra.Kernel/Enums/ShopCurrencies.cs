namespace Hydra.Kernel.Enums;

// Shop configuration uses codes while existing product and order contracts use numeric units.
public static class ShopCurrencies
{
    public static CurrencyType Unit(string? code) => code switch
    {
        "USD" => CurrencyType.Dollar, "EUR" => CurrencyType.Euro, "IRT" => CurrencyType.Toman,
        "IRR" => CurrencyType.Rial, "IQD" => CurrencyType.Dinar, _ => CurrencyType.None
    };
}
