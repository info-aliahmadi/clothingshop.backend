namespace Hydra.Order.Core.Models.Shipping;

// Currency is a read-only guard against applying old amounts after a shop currency change.
public sealed record ShippingSettingsModel(string Currency, string Policy, decimal Cost,
    decimal? FreeShippingThreshold, string PaymentMode, string Revision, bool Available);
