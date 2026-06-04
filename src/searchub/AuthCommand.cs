using Searchub.Configuration;

namespace Searchub;

public static class AuthCommand
{
    public static void Handle(string[] args, TextWriter stderr)
    {
        if (args.Length == 0)
        {
            throw new CommandException("expected auth subcommand: 'login', 'status', or 'logout'");
        }

        switch (args[0])
        {
            case "login":
                HandleLogin(ResolveProvider(args[1..]), args[1..], stderr);
                break;
            case "status":
                HandleStatus(ResolveProvider(args[1..]), stderr);
                break;
            case "logout":
                HandleLogout(ResolveProvider(args[1..]), stderr);
                break;
            default:
                throw new CommandException($"unknown auth subcommand '{args[0]}'. Expected 'login', 'status', or 'logout'");
        }
    }

    private static CredentialProviderDescriptor ResolveProvider(string[] args)
    {
        var providerId = CliLogic.ParseProvider(args);
        // Normalize aliases to canonical credential IDs
        providerId = providerId switch
        {
            "grok-web" or "grok-x" => "grok",
            "bocha-ai" => "bocha",
            _ => providerId
        };
        return CredentialProviderRegistry.Resolve(providerId);
    }

    private static void HandleLogin(CredentialProviderDescriptor provider, string[] args, TextWriter stderr)
    {
        var useStdin = args.Contains("--api-key-stdin");

        string apiKey;

        if (useStdin)
        {
            if (!Console.IsInputRedirected)
            {
                throw new CommandException("--api-key-stdin requires stdin to be redirected");
            }

            apiKey = (Console.In.ReadToEnd() ?? "").Trim();
        }
        else if (!Console.IsInputRedirected)
        {
            apiKey = ReadSecretFromConsole(provider, stderr);
        }
        else
        {
            throw new CommandException(
                $"stdin is redirected but --api-key-stdin was not provided. Use --api-key-stdin for non-interactive input, or run 'searchub auth login --provider {provider.ProviderId}' in an interactive terminal.");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new CommandException("API key cannot be empty");
        }

        CredentialStore.Write(provider.ProviderId, apiKey);
        stderr.WriteLine($"API key saved to {ConfigLoader.GetConfigPath()} for provider '{provider.ProviderId}'.");
    }

    private static string ReadSecretFromConsole(CredentialProviderDescriptor provider, TextWriter stderr)
    {
        stderr.Write($"Enter your {provider.DisplayName} API key: ");
        var chars = new List<char>();

        while (true)
        {
            var keyInfo = Console.ReadKey(true);

            if (keyInfo.Key == ConsoleKey.Enter)
            {
                stderr.WriteLine();
                break;
            }

            if (keyInfo.Key == ConsoleKey.Backspace && chars.Count > 0)
            {
                chars.RemoveAt(chars.Count - 1);
                continue;
            }

            if (keyInfo.KeyChar != 0 && !char.IsControl(keyInfo.KeyChar))
                chars.Add(keyInfo.KeyChar);
        }

        return new string(chars.ToArray());
    }

    private static void HandleStatus(CredentialProviderDescriptor provider, TextWriter stderr)
    {
        var envKey = Environment.GetEnvironmentVariable(provider.CredentialKey);
        if (!string.IsNullOrEmpty(envKey))
        {
            stderr.WriteLine($"status: provider '{provider.ProviderId}' configured via {provider.CredentialKey} environment variable");
            return;
        }

        var (dotEnvKey, dotEnvPath) = Credentials.LoadFromDotEnvWithPath(provider.ProviderId);
        if (!string.IsNullOrEmpty(dotEnvKey))
        {
            stderr.WriteLine($"status: provider '{provider.ProviderId}' configured via .env file ({dotEnvPath})");
            return;
        }

        var localConfigKey = Credentials.LoadFromLocalConfig(provider.ProviderId);
        if (!string.IsNullOrEmpty(localConfigKey))
        {
            stderr.WriteLine($"status: provider '{provider.ProviderId}' configured via local config.json");
            return;
        }

        var storeKey = CredentialStore.Read(provider.ProviderId);
        if (!string.IsNullOrEmpty(storeKey))
        {
            stderr.WriteLine($"status: provider '{provider.ProviderId}' configured via config ({ConfigLoader.GetConfigPath()})");
            return;
        }

        stderr.WriteLine($"status: provider '{provider.ProviderId}' not configured. Run 'searchub auth login --provider {provider.ProviderId}' to set up credentials.");
    }

    private static void HandleLogout(CredentialProviderDescriptor provider, TextWriter stderr)
    {
        if (CredentialStore.Exists(provider.ProviderId))
        {
            CredentialStore.Delete(provider.ProviderId);
            stderr.WriteLine($"config entry for provider '{provider.ProviderId}' cleared.");
        }
        else
        {
            stderr.WriteLine($"no config entry found for provider '{provider.ProviderId}'. Nothing to remove.");
        }

        var envKey = Environment.GetEnvironmentVariable(provider.CredentialKey);
        if (!string.IsNullOrEmpty(envKey))
        {
            stderr.WriteLine($"note: {provider.CredentialKey} is still set in the environment. Search will continue to use it for provider '{provider.ProviderId}'.");
            return;
        }

        var (dotEnvKey, _) = Credentials.LoadFromDotEnvWithPath(provider.ProviderId);
        if (!string.IsNullOrEmpty(dotEnvKey))
        {
            stderr.WriteLine($"note: {provider.CredentialKey} is still set in a .env file. Search will continue to use it for provider '{provider.ProviderId}'.");
            return;
        }

        var localConfigKey = Credentials.LoadFromLocalConfig(provider.ProviderId);
        if (!string.IsNullOrEmpty(localConfigKey))
        {
            stderr.WriteLine($"note: {provider.CredentialKey} is still set in a local config.json. Search will continue to use it for provider '{provider.ProviderId}'.");
        }
    }
}
