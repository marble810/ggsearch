namespace Searchub.Configuration;

/// <summary>
/// Thin wrapper around ConfigLoader for credential storage.
/// API keys are persisted in config.json alongside other provider settings.
/// </summary>
public static class CredentialStore
{
    public static string GetStorePath() => ConfigLoader.GetConfigPath();

    public static string? Read(string providerId) => ConfigLoader.GetApiKey(providerId);

    public static void Write(string providerId, string apiKey) => ConfigLoader.SetApiKey(providerId, apiKey);

    public static void Delete(string providerId) => ConfigLoader.DeleteApiKey(providerId);

    public static bool Exists(string providerId) => ConfigLoader.HasApiKey(providerId);
}
