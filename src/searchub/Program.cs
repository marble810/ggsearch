using Searchub;
using Searchub.Models;
using Searchub.Providers;

var stderr = Console.Error;

try
{
    await MainInner(args, stderr);
}
catch (CommandException ex)
{
    stderr.WriteLine($"error: {ex.Message}");
    Environment.Exit(ex.ExitCode);
}

static async Task MainInner(string[] args, TextWriter stderr)
{
    // Dispatch to meta entrypoints before search flow
    if (args.Length > 0 && args[0] is "--version" or "-V")
    {
        Console.Out.WriteLine($"searchub {VersionInfo.Version}");
        return;
    }

    if (args.Length > 0 && args[0] is "help" or "--help" or "-h")
    {
        DiscoveryCommand.HandleHelp(args[1..], stderr);
        return;
    }

    if (args.Length > 0 && args[0] == "describe")
    {
        DiscoveryCommand.HandleDescribe(stderr);
        return;
    }

    // Dispatch to auth command group when first argument is "auth"
    if (args.Length > 0 && args[0] == "auth")
    {
        AuthCommand.Handle(args[1..], stderr);
        return;
    }

    var providerId = CliLogic.ParseProvider(args);
    var provider = ProviderRegistry.Resolve(providerId);
    var query = ReadQuery(args);
    var model = CliLogic.ParseModel(args, provider.Descriptor.DefaultModel);
    var flags = CliLogic.ParseFlags(args, provider.Descriptor.SupportedFlags ?? []);

    var intent = CliLogic.BuildSearchIntent(providerId, "", query, model, flags);
    var result = await provider.SearchAsync(intent, stderr);
    var output = CliLogic.BuildOutput(result);
    Console.Out.WriteLine(CliLogic.SerializeOutput(output));
}

static string ReadQuery(string[] args)
{
    var positional = CliLogic.GetPositionalArgs(args);

    if (positional.Length == 0)
        throw new CommandException("provide a search query as a positional argument");

    return string.Join(" ", positional);
}
