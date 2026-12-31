using System.Text.Json.Nodes;
using Hydra.Kernel.Setting.Enum;

namespace Hydra.Kernel.Setting.Models;

// The module declares how to bind and validate its settings once, for reads, saves and resets.
public sealed record SettingDefinition<TOptions>(
    string SettingKey,
    string AppSettingKey,
    SettingStorage Storage = SettingStorage.ConfigurationOnly,
    bool IsEncrypted = false,
    Func<TOptions, bool>? Validate = null,
    Func<TOptions>? Defaults = null,
    IReadOnlyDictionary<string, string>? LegacyPaths = null,
    Action<JsonObject>? Upgrade = null,
    Func<TOptions, TOptions>? PrepareDefaults = null) where TOptions : class;

public sealed record SettingSnapshot<TOptions>(TOptions? Value, string Revision, bool Invalid = false)
    where TOptions : class;
