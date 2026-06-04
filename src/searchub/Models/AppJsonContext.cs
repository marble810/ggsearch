using System.Text.Json.Serialization;
using Searchub.Configuration;
using Searchub.Providers;
using Searchub.Providers.Bocha;
using Searchub.Providers.Exa;
using Searchub.Providers.Grok;
using Searchub.Providers.Tavily;

namespace Searchub.Models;

[JsonSerializable(typeof(XaiRequest))]
[JsonSerializable(typeof(XaiResponse))]
[JsonSerializable(typeof(GeminiGenerateContentRequest))]
[JsonSerializable(typeof(GeminiGenerateContentResponse))]
[JsonSerializable(typeof(CliOutput))]
[JsonSerializable(typeof(XaiTool))]
[JsonSerializable(typeof(XaiOutputItem))]
[JsonSerializable(typeof(XaiContentBlock))]
[JsonSerializable(typeof(XaiAnnotation))]
[JsonSerializable(typeof(CliCitation))]
[JsonSerializable(typeof(CliDiscoveryDocument))]
[JsonSerializable(typeof(CommandGroup))]
[JsonSerializable(typeof(FlagInfo))]
[JsonSerializable(typeof(SubcommandInfo))]
[JsonSerializable(typeof(ExampleInfo))]
[JsonSerializable(typeof(CredentialInfo))]
[JsonSerializable(typeof(ProviderDescriptor))]
[JsonSerializable(typeof(FlagDeclaration))]
[JsonSerializable(typeof(SearchubConfig))]
[JsonSerializable(typeof(ProviderConfigEntry))]
[JsonSerializable(typeof(ExaSearchRequest))]
[JsonSerializable(typeof(ExaSearchResponse))]
[JsonSerializable(typeof(ExaResult))]
[JsonSerializable(typeof(TavilySearchRequest))]
[JsonSerializable(typeof(TavilySearchResponse))]
[JsonSerializable(typeof(TavilyResult))]
[JsonSerializable(typeof(BochaApiResponse))]
[JsonSerializable(typeof(BochaSearchRequest))]
[JsonSerializable(typeof(BochaAiSearchRequest))]
[JsonSerializable(typeof(BochaSearchResponse))]
[JsonSerializable(typeof(BochaWebPage))]
internal partial class AppJsonContext : JsonSerializerContext
{
}
