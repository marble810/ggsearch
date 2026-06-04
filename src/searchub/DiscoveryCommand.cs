using System.Text.Json;
using Searchub.Models;

namespace Searchub;

/// <summary>
/// Handles discovery entrypoints: human-readable help and machine-readable describe output.
/// These entrypoints do not require credentials or network access.
/// </summary>
public static class DiscoveryCommand
{
    /// <summary>
    /// Handle the 'help' command. With no arguments or an unknown topic, prints root help.
    /// Known topics: "search", "auth".
    /// Also handles "help search --provider <id>" to show provider-specific flags.
    /// </summary>
    public static void HandleHelp(string[] args, TextWriter stderr)
    {
        if (args.Length == 0)
        {
            Console.Out.Write(CommandRegistry.GetRootHelp());
            return;
        }

        var topic = args[0].ToLowerInvariant();

        // Check for "help search --provider <id>"
        if (topic == "search" && args.Length > 2)
        {
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--provider" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                {
                    var providerId = args[i + 1];
                    try
                    {
                        Console.Out.Write(CommandRegistry.GetProviderSearchHelp(providerId));
                        return;
                    }
                    catch (CommandException ex)
                    {
                        stderr.WriteLine($"error: {ex.Message}");
                        Console.Out.Write(CommandRegistry.GetSearchHelp());
                        return;
                    }
                }
            }
        }

        switch (topic)
        {
            case "search":
                Console.Out.Write(CommandRegistry.GetSearchHelp());
                break;
            case "auth":
                Console.Out.Write(CommandRegistry.GetAuthHelp());
                break;
            default:
                Console.Out.Write(CommandRegistry.GetRootHelp());
                break;
        }
    }

    /// <summary>
    /// Handle the 'describe' command. Emits a JSON discovery document to stdout.
    /// </summary>
    public static void HandleDescribe(TextWriter stderr)
    {
        var doc = CommandRegistry.BuildDiscoveryDocument();
        var json = JsonSerializer.Serialize(doc, AppJsonContext.Default.CliDiscoveryDocument);
        Console.Out.WriteLine(json);
    }
}
