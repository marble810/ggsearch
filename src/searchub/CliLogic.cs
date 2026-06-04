using System.Globalization;
using System.Text.Json;
using Searchub.Models;

namespace Searchub;

public class CommandException : Exception
{
    public CommandException(string message, int exitCode = 1) : base(message)
    {
        ExitCode = exitCode;
    }

    public int ExitCode { get; }
}

public static class CliLogic
{
    public static CliOutput BuildOutput(SearchResult result)
    {
        return new CliOutput
        {
            Provider = result.Provider,
            Tool = result.Tool,
            Model = result.Model,
            Answer = result.Answer,
            Citations = result.Citations,
            Id = result.Id
        };
    }

    public static SearchIntent BuildSearchIntent(string provider, string tool, string query, string model, SearchFlags? flags)
    {
        return new SearchIntent
        {
            Provider = provider,
            Tool = tool,
            Model = model,
            Query = query,
            Flags = flags ?? new SearchFlags()
        };
    }

    public static string ParseProvider(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--provider")
            {
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--"))
                    throw new CommandException("--provider requires a value");

                return args[i + 1];
            }
        }

        throw new CommandException("--provider is required");
    }

    public static string ParseModel(string[] args, string defaultModel)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--model")
            {
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--"))
                    throw new CommandException("--model requires a value");

                return args[i + 1];
            }
        }

        return defaultModel;
    }

    public static string SerializeOutput(CliOutput output)
    {
        return JsonSerializer.Serialize(output, AppJsonContext.Default.CliOutput);
    }

    public static string[] GetPositionalArgs(string[] args)
    {
        var positional = new List<string>();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--provider" || args[i] == "--model")
            {
                i++; // skip value
                continue;
            }
            if (args[i].StartsWith("--"))
            {
                if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                    i++;
                continue;
            }
            positional.Add(args[i]);
        }
        return [.. positional];
    }

    public static SearchFlags ParseFlags(string[] args, List<FlagDeclaration> supportedFlags)
    {
        // First pass: collect raw values into a dictionary for repeatable flags
        var repeatableValues = new Dictionary<string, List<string>>();
        var singleValues = new Dictionary<string, string>();
        var boolFlags = new HashSet<string>();

        for (int i = 0; i < args.Length; i++)
        {
            var flag = supportedFlags.FirstOrDefault(f => f.Name == args[i]);
            if (flag == null)
            {
                if (args[i] is "--provider" or "--model" || !args[i].StartsWith("--"))
                    continue;
                throw new CommandException($"unsupported flag '{args[i]}'. Run 'searchub help search --provider <id>' to see supported flags.");
            }

            switch (flag.Type)
            {
                case "bool":
                    boolFlags.Add(flag.Name);
                    break;
                case "int":
                    if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out _))
                        throw new CommandException($"flag '{flag.Name}' requires an integer value");
                    singleValues[flag.Name] = args[i + 1];
                    i++;
                    break;
                case "string":
                case "date":
                    if (i + 1 >= args.Length || args[i + 1].StartsWith("--"))
                        throw new CommandException($"flag '{flag.Name}' requires a value");
                    var val = args[i + 1];
                    if (flag.Values != null && !flag.Values.Contains(val))
                        throw new CommandException($"invalid value '{val}' for '{flag.Name}'. Allowed: {string.Join(", ", flag.Values)}");
                    if (flag.Repeatable)
                    {
                        if (!repeatableValues.ContainsKey(flag.Name))
                            repeatableValues[flag.Name] = [];
                        repeatableValues[flag.Name].Add(val);
                    }
                    else
                    {
                        singleValues[flag.Name] = val;
                    }
                    i++;
                    break;
            }
        }

        // Second pass: build strongly-typed SearchFlags
        return new SearchFlags
        {
            Count = TryGetInt(singleValues, "--count"),
            IncludeDomains = TryGetList(repeatableValues, "--include-domains"),
            ExcludeDomains = TryGetList(repeatableValues, "--exclude-domains"),
            FromDate = TryGetString(singleValues, "--from-date"),
            ToDate = TryGetString(singleValues, "--to-date"),
            AllowDomains = TryGetList(repeatableValues, "--allow-domain"),
            BlockDomains = TryGetList(repeatableValues, "--exclude-domain"),
            AllowHandles = TryGetList(repeatableValues, "--allow-handle"),
            ExcludeHandles = TryGetList(repeatableValues, "--exclude-handle"),
            EnableImageUnderstanding = boolFlags.Contains("--enable-image-understanding"),
            EnableVideoUnderstanding = boolFlags.Contains("--enable-video-understanding"),
            SearchType = TryGetString(singleValues, "--search-type"),
            SearchDepth = TryGetString(singleValues, "--search-depth"),
            Topic = TryGetString(singleValues, "--topic"),
            IncludeRawContent = boolFlags.Contains("--include-raw-content"),
            Freshness = TryGetString(singleValues, "--freshness"),
            EnableSummary = boolFlags.Contains("--enable-summary"),
        };
    }

    private static int? TryGetInt(Dictionary<string, string> values, string key)
        => values.TryGetValue(key, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : null;

    private static string? TryGetString(Dictionary<string, string> values, string key)
        => values.TryGetValue(key, out var v) ? v : null;

    private static List<string>? TryGetList(Dictionary<string, List<string>> values, string key)
        => values.TryGetValue(key, out var list) && list.Count > 0 ? list : null;
}