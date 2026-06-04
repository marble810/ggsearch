namespace Searchub.Configuration;

public class CredentialProviderDescriptor
{
    public required string ProviderId { get; set; }

    public required string DisplayName { get; set; }

    public required string CredentialKey { get; set; }
}

public static class CredentialProviderRegistry
{
    private static readonly IReadOnlyList<CredentialProviderDescriptor> Providers =
    [
        new()
        {
            ProviderId = "grok",
            DisplayName = "Grok / xAI",
            CredentialKey = "XAI_API_KEY"
        },
        new()
        {
            ProviderId = "gemini",
            DisplayName = "Gemini / Google",
            CredentialKey = "GEMINI_API_KEY"
        },
        new()
        {
            ProviderId = "tavily",
            DisplayName = "Tavily",
            CredentialKey = "TAVILY_API_KEY"
        },
        new()
        {
            ProviderId = "exa",
            DisplayName = "Exa",
            CredentialKey = "EXA_API_KEY"
        },
        new()
        {
            ProviderId = "bocha",
            DisplayName = "Bocha Web Search",
            CredentialKey = "BOCHA_API_KEY"
        },
        new()
        {
            ProviderId = "bocha-ai",
            DisplayName = "Bocha AI Search",
            CredentialKey = "BOCHA_API_KEY"
        }
    ];

    public static IReadOnlyList<CredentialProviderDescriptor> Descriptors => Providers;

    public static CredentialProviderDescriptor Resolve(string providerId)
    {
        var descriptor = Providers.FirstOrDefault(candidate =>
            string.Equals(candidate.ProviderId, providerId, StringComparison.OrdinalIgnoreCase));

        if (descriptor is not null)
        {
            return descriptor;
        }

        var supportedProviders = string.Join(", ", Providers.Select(candidate => candidate.ProviderId));
        throw new CommandException($"unknown provider '{providerId}'. Supported providers: {supportedProviders}");
    }
}