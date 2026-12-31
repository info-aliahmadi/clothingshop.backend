# Business settings

Hydra reads business settings through a feature service such as `IShopSettingService`. The shared `ISettingService` contract lives in Kernel. Infrastructure implements database access, JSON serialization, validation, concurrency checks and encryption.

## Defaults and storage

Apply the ShippingSettings migration before using typed settings. Its partial unique index protects keys beginning with `Settings.`. Startup initializes the seven registered feature services after migrations. First reads also initialize missing values in test and bootstrap hosts.

| Database key | Configuration section |
| --- | --- |
| Settings.Shop | GeneralSetting:ShopSetting |
| Settings.ProductReview | ProductSetting:ProductReviewSetting |
| Settings.Subscription | CrmSetting:SubscriptionSetting |
| Settings.AbandonedCart | CrmSetting:AbandonedCartSetting |
| Settings.OrderPolicy | OrderSetting:OrderPolicySetting |
| Settings.GiftWrap | OrderSetting:GiftWrapSetting |
| Settings.Shipping | OrderSetting:ShippingSetting |

Shipping uses the shop currency and stores a currency stamp alongside the rate. Existing nested rates are read automatically and saved in the flat format on the next edit. Checkout rejects a rate saved under a different shop currency. Existing deployments can still use their historical shipping rates when the Shipping section is absent.

An existing row wins over the configuration file. Use the feature service's `ResetAsync` to restore current deployment defaults. Corrupt records stay intact for diagnosis. A malformed required setting can prevent startup.

The shop has one name across languages. Older database rows use the shop’s default language first, then another populated name. During first initialization or reset, legacy `Authentication:Payment:Currency` and `Catalog:Name` overrides are honored. The higher priority provider wins. Within one provider the new shop property wins.

## Adding a feature

1. Add a model named `ExampleOptions` with defaults in the base and example appsettings files.
2. Define `IExampleSettingService` and implement `ExampleSettingService` using `FeatureSettingService<ExampleOptions>`.
3. Declare `ExampleSettingKey` and a single `SettingDefinition<ExampleOptions>` for the feature. Supply validation rules for loaded and saved values. Only explicitly opt into database storage for business settings.
4. Register the feature through `AddFeatureSetting` in its owning module. Inject the feature contract into consumers. Resolve a new scope for each background job.
5. For dashboard editing, return a safe DTO and the current revision. Pass the revision to the central save operation to detect stale edits. Test stale saves, invalid input, defaults and reset.

The raw settings list is cached within one dependency injection scope and refreshed after writes. A new request observes committed changes. A read returns a deserialized model. To persist an edit, call the feature save method.

## Deployment secrets

Configuration-only definitions skip database reads and reject save and reset operations. Keep database connection strings and the entire PayPal and Zarinpal configurations in deployment configuration. Database backup scheduling is a separate business setting.

For database-backed credentials, opt into encryption and keep secrets out of response models and logs. An empty `DataProtection:KeyDirectory` leaves key storage to ASP.NET Core. For replaceable Linux hosts, set `DataProtection__KeyDirectory` to an access-restricted persistent volume outside the deployment directory. Protect that volume at rest and back up the key ring separately from PostgreSQL. Losing those keys makes encrypted settings unreadable.
