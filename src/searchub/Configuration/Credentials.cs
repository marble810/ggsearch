namespace Searchub.Configuration;

public static class Credentials
{
    public static string Resolve(string providerId, TextWriter errorOutput)
    {
        var provider = CredentialProviderRegistry.Resolve(providerId);

        var key = Environment.GetEnvironmentVariable(provider.CredentialKey);
        if (!string.IsNullOrEmpty(key))
            return key;

        key = LoadFromDotEnv(providerId);
        if (!string.IsNullOrEmpty(key))
            return key;

        key = LoadFromLocalConfig(providerId);
        if (!string.IsNullOrEmpty(key))
            return key;

        key = ConfigLoader.GetApiKey(providerId);
        if (!string.IsNullOrEmpty(key))
            return key;

        throw new CommandException(
            $"{provider.CredentialKey} is not set for provider '{provider.ProviderId}'. Provide it via the environment variable, a .env file, a local config.json, or run 'searchub auth login --provider {provider.ProviderId}'.");
    }

    /// <summary>
    /// Look up provider api_key from a config.json file walked up from cwd.
    /// </summary>
    public static string? LoadFromLocalConfig(string providerId)
    {
        var dir = Directory.GetCurrentDirectory();
        while (dir != null)
        {
            var path = Path.Combine(dir, "config.json");
            if (File.Exists(path))
            {
                try
                {
                    var json = File.ReadAllText(path);
                    var config = System.Text.Json.JsonSerializer.Deserialize(json, Models.AppJsonContext.Default.SearchubConfig);
                    if (config?.Providers?.TryGetValue(providerId, out var entry) == true
                        && !string.IsNullOrEmpty(entry.ApiKey))
                    {
                        return entry.ApiKey;
                    }
                }
                catch
                {
                    // skip unparseable config.json files
                }
            }

            var parent = Directory.GetParent(dir);
            if (parent == null) break;
            dir = parent.FullName;
        }

        return null;
    }

    public static string? LoadFromDotEnv(string providerId)
    {
        var (key, _) = LoadFromDotEnvWithPath(providerId);
        return key;
    }

    public static (string? key, string? path) LoadFromDotEnvWithPath(string providerId)
    {
        var provider = CredentialProviderRegistry.Resolve(providerId);
        return LoadFromDotEnvWithPathForKey(provider.CredentialKey);
    }

    private static (string? key, string? path) LoadFromDotEnvWithPathForKey(string envKey)
    {
        var dir = Directory.GetCurrentDirectory();
        while (dir != null)
        {
            var path = Path.Combine(dir, ".env");
            if (File.Exists(path))
            {
                foreach (var line in File.ReadAllLines(path))
                {
                    var trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed[0] == '#')
                        continue;

                    var eq = trimmed.IndexOf('=');
                    if (eq < 0) continue;

                    var key = trimmed[..eq].Trim();
                    if (key != envKey) continue;

                    var val = trimmed[(eq + 1)..].Trim().Trim('"', '\'');
                    if (val.Length > 0)
                        return (val, Path.GetFullPath(path));
                }
            }

            var parent = Directory.GetParent(dir);
            if (parent == null) break;
            dir = parent.FullName;
        }

        return (null, null);
    }
}
