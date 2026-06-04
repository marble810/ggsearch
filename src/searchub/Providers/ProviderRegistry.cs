using Searchub.Providers.Bocha;
using Searchub.Providers.Exa;
using Searchub.Providers.Tavily;

using Searchub.Configuration;

namespace Searchub.Providers;

public static class ProviderRegistry
{
    private static readonly IReadOnlyList<ISearchProvider> AllProviders =
    [
        new GrokSearchProvider("grok"),      // both
        new GrokSearchProvider("grok-web"),  // web only
        new GrokSearchProvider("grok-x"),    // x only
        new GeminiSearchProvider(),
        new ExaSearchProvider(),
        new TavilySearchProvider(),
        new BochaSearchProvider(),
        new BochaAiSearchProvider()
    ];

    private static IReadOnlyList<ISearchProvider> ActiveProviders =>
        AllProviders.Where(p => ConfigLoader.IsProviderEnabled(
            p.Descriptor.Id,
            defaultEnabled: p.Descriptor.Id is not ("bocha-ai"))).ToList();

    public static IReadOnlyList<ProviderDescriptor> Descriptors =>
        ActiveProviders.Select(provider => provider.Descriptor).ToList();

    public static ISearchProvider Resolve(string providerId)
    {
        var provider = ActiveProviders.FirstOrDefault(candidate =>
            string.Equals(candidate.Descriptor.Id, providerId, StringComparison.OrdinalIgnoreCase));

        if (provider is not null)
        {
            return provider;
        }

        // Check if the provider exists but is disabled (e.g. bocha-ai opt-in)
        var allMatch = AllProviders.FirstOrDefault(candidate =>
            string.Equals(candidate.Descriptor.Id, providerId, StringComparison.OrdinalIgnoreCase));
        if (allMatch is not null)
        {
            throw new CommandException(
                $"provider '{providerId}' is not enabled. Set 'enabled: true' in config.json to use it.");
        }

        var supportedProviders = string.Join(", ", ActiveProviders.Select(candidate => candidate.Descriptor.Id));
        throw new CommandException($"unknown provider '{providerId}'. Supported providers: {supportedProviders}");
    }
}
