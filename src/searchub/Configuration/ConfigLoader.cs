using System.Text.Json;
using Searchub.Models;

namespace Searchub.Configuration;

public static class ConfigLoader
{
    private static string ConfigDir =>
        Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "searchub");

    private static string ConfigPath => Path.Combine(ConfigDir, "config.json");

    // Legacy path for migration
    private static readonly string LegacyConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".config", "searchub");

    private static readonly string LegacyConfigPath = Path.Combine(LegacyConfigDir, "config.json");

    private static SearchubConfig? _cached;

    public static string GetConfigPath() => ConfigPath;

    private static SearchubConfig LoadConfig()
    {
        if (_cached is not null) return _cached;

        // Try new path first, then legacy path (migrate if needed)
        if (File.Exists(ConfigPath))
        {
            _cached = ParseConfigFile(ConfigPath);
        }
        else if (File.Exists(LegacyConfigPath))
        {
            _cached = ParseConfigFile(LegacyConfigPath);
            // Migrate to new path asynchronously (best-effort)
            MigrateLegacyConfig();
        }
        else
        {
            _cached = new SearchubConfig();
        }

        return _cached;
    }

    private static SearchubConfig ParseConfigFile(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize(json, AppJsonContext.Default.SearchubConfig)
                   ?? new SearchubConfig();
        }
        catch
        {
            Console.Error.WriteLine("warning: failed to parse config.json, using defaults");
            return new SearchubConfig();
        }
    }

    private static void MigrateLegacyConfig()
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            File.Copy(LegacyConfigPath, ConfigPath, overwrite: false);
        }
        catch
        {
            // best-effort; if migration fails, we still operate from _cached
        }
    }

    /// <summary>
    /// Persist the current in-memory config to disk.
    /// </summary>
    public static void SaveConfig()
    {
        Directory.CreateDirectory(ConfigDir);
        var json = JsonSerializer.Serialize(_cached, AppJsonContext.Default.SearchubConfig);
        File.WriteAllText(ConfigPath, json);

        if (!OperatingSystem.IsWindows())
        {
            try { File.SetUnixFileMode(ConfigPath, UnixFileMode.UserRead | UnixFileMode.UserWrite); }
            catch { /* best-effort */ }
        }
    }

    // ── API Key ──────────────────────────────────────────────────────

    public static string? GetApiKey(string providerId)
    {
        var config = LoadConfig();
        return config.Providers.TryGetValue(providerId, out var entry) ? entry.ApiKey : null;
    }

    public static void SetApiKey(string providerId, string apiKey)
    {
        var config = LoadConfig();
        if (!config.Providers.TryGetValue(providerId, out var entry))
        {
            entry = new ProviderConfigEntry();
            config.Providers[providerId] = entry;
        }
        entry.ApiKey = apiKey;
        SaveConfig();
    }

    public static void DeleteApiKey(string providerId)
    {
        var config = LoadConfig();
        if (!config.Providers.TryGetValue(providerId, out var entry)) return;

        entry.ApiKey = null;

        // Remove the provider entry entirely only if no other fields are set
        if (entry.BaseUrl is null && entry.Enabled is null)
        {
            config.Providers.Remove(providerId);
        }

        SaveConfig();
    }

    public static bool HasApiKey(string providerId)
    {
        return !string.IsNullOrEmpty(GetApiKey(providerId));
    }

    // ── Misc ─────────────────────────────────────────────────────────

    public static string? GetBaseUrl(string providerId, bool allowsCustomUrl)
    {
        if (!allowsCustomUrl) return null;
        var config = LoadConfig();
        return config.Providers.TryGetValue(providerId, out var entry) ? entry.BaseUrl : null;
    }

    /// <summary>
    /// Returns whether a provider is enabled per config.
    /// If config has an explicit "enabled" value, that wins.
    /// If no config entry exists, falls back to <paramref name="defaultEnabled"/>.
    /// </summary>
    public static bool IsProviderEnabled(string providerId, bool defaultEnabled)
    {
        var config = LoadConfig();
        if (config.Providers.TryGetValue(providerId, out var entry) && entry.Enabled.HasValue)
        {
            return entry.Enabled.Value;
        }
        return defaultEnabled;
    }

    /// <summary>
    /// Clear the in-memory cache (used after external config mutation).
    /// </summary>
    internal static void InvalidateCache()
    {
        _cached = null;
    }
}
