using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hydra.Infrastructure.Data;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Resources;
using Hydra.Kernel.Setting.Domain;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Hydra.Infrastructure.Setting;

public sealed partial class SettingService(ApplicationDbContext db, IConfiguration configuration,
    ISettingEncryptionService encryption, IStringLocalizer<SharedResource> text, ILogger<SettingService> logger)
    : ISettingService
{
    // Cache ciphertext and raw JSON only for this scope. Each new request or job sees committed changes.
    private List<SiteSetting>? cache;
    private IQueryable<SiteSetting> Rows => db.Set<SiteSetting>().AsNoTracking();
    public List<SiteSetting> GetAll() => cache ??= Rows.ToList();
    public SiteSetting? GetByKey(string key) => GetAll().FirstOrDefault(x => x.Key == key);
    public SiteSetting? GetById(int id) => GetAll().SingleOrDefault(x => x.Id == id);

    private static string Revision(string? raw) => raw == null ? "initial" :
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    // A storage flag cannot opt deployment credentials into database persistence.
    private static bool Reserved(string path) => path.Split(':', '.').Any(part =>
        part.Equals("DefaultConnection", StringComparison.OrdinalIgnoreCase) ||
        part.Contains("ConnectionString", StringComparison.OrdinalIgnoreCase) ||
        part.Contains("PayPal", StringComparison.OrdinalIgnoreCase) ||
        part.Contains("Zarinpal", StringComparison.OrdinalIgnoreCase));

    private static bool Persist<T>(SettingDefinition<T> definition) where T : class =>
        definition.Storage == SettingStorage.Database &&
        definition.SettingKey.StartsWith("Settings.", StringComparison.Ordinal) &&
        definition.LegacyPaths?.Values.Any(Reserved) != true &&
        !Reserved(definition.AppSettingKey) && !Reserved(definition.SettingKey) && !Reserved(typeof(T).Name);

    public T Defaults<T>(SettingDefinition<T> definition) where T : class
    {
        var path = definition.AppSettingKey.Replace('.', ':');
        var value = definition.Defaults != null ? definition.Defaults() : Bind<T>(path, definition.LegacyPaths);
        if (value != null && definition.PrepareDefaults != null) value = definition.PrepareDefaults(value);
        if (value == null || definition.Validate?.Invoke(value) == false)
            throw new InvalidOperationException(text["SettingDefaultsInvalid", definition.SettingKey]);
        return value;
    }

    private T? Bind<T>(string path, IReadOnlyDictionary<string, string>? legacyPaths) where T : class
    {
        var section = configuration.GetSection(path);
        if (legacyPaths == null || configuration is not IConfigurationRoot root) return section.Get<T>();

        // A legacy environment override still outranks base JSON. At equal priority the new path wins.
        var values = section.AsEnumerable(makePathsRelative: true).ToDictionary(pair => pair.Key, pair => pair.Value,
            StringComparer.OrdinalIgnoreCase);
        foreach (var (property, previous) in legacyPaths)
        {
            foreach (var provider in root.Providers.Reverse())
            {
                if (provider.TryGet(path + ":" + property, out _)) break;
                if (!provider.TryGet(previous, out var legacy)) continue;
                values[property] = legacy;
                break;
            }
        }
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build().Get<T>();
    }

    private string Encode<T>(SettingDefinition<T> definition, T value) where T : class
    {
        var json = JsonSerializer.Serialize(value);
        return definition.IsEncrypted ? encryption.Encrypt(definition.SettingKey, json) : json;
    }

    private SettingSnapshot<T> Decode<T>(SettingDefinition<T> definition, SiteSetting row) where T : class
    {
        var revision = Revision(row.Value);
        try
        {
            if (row.Value == null) throw new JsonException();
            var json = definition.IsEncrypted ? encryption.Decrypt(row.Key, row.Value) : row.Value;
            // Normalize legacy shapes on read. Only an explicit save rewrites the stored JSON.
            T? value;
            if (definition.Upgrade == null) value = JsonSerializer.Deserialize<T>(json);
            else
            {
                if (JsonNode.Parse(json) is not JsonObject payload) throw new JsonException();
                definition.Upgrade(payload);
                value = payload.Deserialize<T>();
            }
            if (value != null && definition.Validate?.Invoke(value) != false) return new(value, revision);
        }
        catch (Exception ex) when (ex is JsonException or CryptographicException or FormatException)
        {
            // Malformed records are never replaced by defaults during a read.
        }
        logger.LogWarning("Unreadable setting {Key}", row.Key);
        return new(null, revision, true);
    }

    public T Get<T>(SettingDefinition<T> definition) where T : class =>
        Read(definition).Value ?? throw new InvalidOperationException(text["SettingUnreadable", definition.SettingKey]);

    public async Task<T> GetAsync<T>(SettingDefinition<T> definition, CancellationToken token = default) where T : class
    {
        token.ThrowIfCancellationRequested();
        if (!Persist(definition)) return Defaults(definition);
        cache ??= await Rows.ToListAsync(token);
        var key = definition.SettingKey;
        if (GetByKey(key) == null)
        {
            await InsertAsync(definition, Encode(definition, Defaults(definition)), token);
            cache = await Rows.ToListAsync(token);
        }
        return Get(definition);
    }

    public SettingSnapshot<T> Read<T>(SettingDefinition<T> definition) where T : class
    {
        if (!Persist(definition)) return new(Defaults(definition), "configuration");
        var key = definition.SettingKey;
        if (GetByKey(key) is { } existing) return Decode(definition, existing);
        var raw = Encode(definition, Defaults(definition));
        var type = (int)(definition.IsEncrypted ? SettingValueTypeEnum.String : SettingValueTypeEnum.Json);
        // A concurrent initializer may have won. Read its actual value, never overwrite it.
        db.Database.ExecuteSqlInterpolated(
            $"INSERT INTO infra.setting (key, value, value_type) VALUES ({key}, {raw}, {type}) ON CONFLICT (key) WHERE key LIKE 'Settings.%' DO NOTHING");
        cache = null;
        return Decode(definition, GetByKey(key) ?? throw new InvalidOperationException(text["SettingRowNotFound"]));
    }

    private Task<int> InsertAsync<T>(SettingDefinition<T> definition, string raw, CancellationToken token) where T : class
    {
        var type = (int)(definition.IsEncrypted ? SettingValueTypeEnum.String : SettingValueTypeEnum.Json);
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO infra.setting (key, value, value_type) VALUES ({definition.SettingKey}, {raw}, {type}) ON CONFLICT (key) WHERE key LIKE 'Settings.%' DO NOTHING", token);
    }

    private Result Invalid(string resource) => new() { Status = ResultStatusEnum.InvalidValidation, Message = text[resource] };

    public Task<Result> ResetAsync<T>(SettingDefinition<T> definition, string? revision = null,
        CancellationToken token = default) where T : class => !Persist(definition)
        ? Task.FromResult(Invalid("SettingConfigurationOnly"))
        : SaveAsync(definition, Defaults(definition), revision, token);

    public async Task<Result> SaveAsync<T>(SettingDefinition<T> definition, T options, string? revision = null,
        CancellationToken token = default) where T : class
    {
        if (!Persist(definition)) return Invalid("SettingConfigurationOnly");
        if (options == null || definition.Validate?.Invoke(options) == false) return Invalid("SettingInvalid");
        cache ??= await Rows.ToListAsync(token);
        var key = definition.SettingKey;
        var previous = GetByKey(key);
        if (revision != null && Revision(previous?.Value) != revision) return Invalid("SettingChanged");
        var raw = Encode(definition, options);
        var type = definition.IsEncrypted ? SettingValueTypeEnum.String : SettingValueTypeEnum.Json;
        // Compare the original payload in the database as well as the caller's revision.
        var count = previous == null
            ? await InsertAsync(definition, raw, token)
            : await Rows.Where(row => row.Key == key && row.Value == previous.Value)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.Value, raw).SetProperty(row => row.ValueType, type), token);
        cache = null;
        if (count != 1) return Invalid("SettingChanged");
        logger.LogInformation("Updated setting {Key}", key);
        return new() { Message = text["SettingSaved"] };
    }
}
