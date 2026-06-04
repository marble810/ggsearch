using Searchub;
using Searchub.Configuration;

namespace Searchub.Tests;

public class AuthFlowTests
{
    [Fact]
    public void CredentialStore_WriteAndReadMultipleProviders()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        try
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();

            CredentialStore.Write("grok", "grok-key");
            CredentialStore.Write("gemini", "gemini-key");
            Assert.True(CredentialStore.Exists("grok"));
            Assert.True(CredentialStore.Exists("gemini"));
            Assert.Equal("grok-key", CredentialStore.Read("grok"));
            Assert.Equal("gemini-key", CredentialStore.Read("gemini"));

            var expectedPath = Path.Combine(tempDir, "config.json");
            Assert.Equal(expectedPath, CredentialStore.GetStorePath());
            Assert.True(File.Exists(expectedPath));
            var contents = File.ReadAllText(expectedPath);
            Assert.Contains("grok-key", contents);
            Assert.Contains("gemini-key", contents);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            ConfigLoader.InvalidateCache();
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void CredentialStore_Delete_RemovesOnlySelectedProvider()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        try
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();
            CredentialStore.Write("grok", "grok-key");
            CredentialStore.Write("gemini", "gemini-key");

            Assert.True(CredentialStore.Exists("grok"));
            Assert.True(CredentialStore.Exists("gemini"));

            CredentialStore.Delete("gemini");

            Assert.True(CredentialStore.Exists("grok"));
            Assert.False(CredentialStore.Exists("gemini"));
            Assert.Equal("grok-key", CredentialStore.Read("grok"));
            Assert.Null(CredentialStore.Read("gemini"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            ConfigLoader.InvalidateCache();
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void CredentialStore_ReadNonexistentReturnsNull()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        try
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();

            Assert.Null(CredentialStore.Read("grok"));
            Assert.False(CredentialStore.Exists("grok"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            ConfigLoader.InvalidateCache();
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void CredentialResolution_EnvVarOverridesDotEnvAndStore()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var workDir = Path.Combine(tempDir, "work");
        Directory.CreateDirectory(workDir);
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousKey = Environment.GetEnvironmentVariable("XAI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();
            CredentialStore.Write("grok", "store-key");

            File.WriteAllText(Path.Combine(workDir, ".env"), "XAI_API_KEY=dotenv-key");
            // cwd is a subdirectory without config.json so local config lookup doesn't shadow
            Directory.SetCurrentDirectory(workDir);

            Environment.SetEnvironmentVariable("XAI_API_KEY", "env-key");

            var stderr = new StringWriter();
            var result = Credentials.Resolve("grok", stderr);
            Assert.Equal("env-key", result);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("XAI_API_KEY", previousKey);
            ConfigLoader.InvalidateCache();
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void CredentialResolution_DotEnvOverridesStore_ForGemini()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var configHome = Path.Combine(tempDir, "config-home");
        var workDir = Path.Combine(tempDir, "work");
        Directory.CreateDirectory(configHome);
        Directory.CreateDirectory(workDir);
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", configHome);
            ConfigLoader.InvalidateCache();
            CredentialStore.Write("gemini", "store-key");

            File.WriteAllText(Path.Combine(workDir, ".env"), "GEMINI_API_KEY=dotenv-key");
            // cwd is a directory with no config.json in its ancestor chain
            Directory.SetCurrentDirectory(workDir);

            var stderr = new StringWriter();
            var result = Credentials.Resolve("gemini", stderr);
            Assert.Equal("dotenv-key", result);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", previousKey);
            ConfigLoader.InvalidateCache();
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void CredentialResolution_StoreFallback_ForGemini()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var configHome = Path.Combine(tempDir, "config-home");
        var workDir = Path.Combine(tempDir, "work");
        Directory.CreateDirectory(configHome);
        Directory.CreateDirectory(workDir);
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", configHome);
            ConfigLoader.InvalidateCache();
            CredentialStore.Write("gemini", "store-key");

            // cwd is a directory with no config.json in its ancestor chain
            Directory.SetCurrentDirectory(workDir);

            var stderr = new StringWriter();
            var result = Credentials.Resolve("gemini", stderr);
            Assert.Equal("store-key", result);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", previousKey);
            ConfigLoader.InvalidateCache();
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void CredentialResolution_DoesNotUseOtherProviderSources()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var configHome = Path.Combine(tempDir, "config-home");
        var workDir = Path.Combine(tempDir, "work");
        Directory.CreateDirectory(configHome);
        Directory.CreateDirectory(workDir);
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousXaiKey = Environment.GetEnvironmentVariable("XAI_API_KEY");
        var previousGeminiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("XAI_API_KEY", "env-grok-key");
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", configHome);
            ConfigLoader.InvalidateCache();
            CredentialStore.Write("grok", "store-grok-key");
            File.WriteAllText(Path.Combine(workDir, ".env"), "XAI_API_KEY=dotenv-grok-key");
            // cwd is a directory with no config.json in its ancestor chain
            Directory.SetCurrentDirectory(workDir);

            var stderr = new StringWriter();
            var ex = Assert.Throws<CommandException>(() => Credentials.Resolve("gemini", stderr));

            Assert.Contains("GEMINI_API_KEY is not set", ex.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("XAI_API_KEY", previousXaiKey);
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", previousGeminiKey);
            ConfigLoader.InvalidateCache();
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void AuthStatus_ReportsNotConfigured()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var workDir = Path.Combine(tempDir, "work");
        Directory.CreateDirectory(workDir);
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousKey = Environment.GetEnvironmentVariable("XAI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("XAI_API_KEY", null);
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();
            // cwd is a subdirectory without config.json so local lookup won't match
            Directory.SetCurrentDirectory(workDir);

            var stderr = new StringWriter();
            AuthCommand.Handle(["status", "--provider", "grok"], stderr);
            var output = stderr.ToString();

            Assert.Contains("provider 'grok' not configured", output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("XAI_API_KEY", previousKey);
            ConfigLoader.InvalidateCache();
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void AuthStatus_ReportsConfigForGemini()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var configHome = Path.Combine(tempDir, "config-home");
        var workDir = Path.Combine(tempDir, "work");
        Directory.CreateDirectory(configHome);
        Directory.CreateDirectory(workDir);
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
            // global config lives in a separate directory from cwd's ancestor chain
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", configHome);
            ConfigLoader.InvalidateCache();
            CredentialStore.Write("gemini", "store-key");
            // cwd is a directory with no config.json in its ancestor chain
            Directory.SetCurrentDirectory(workDir);

            var stderr = new StringWriter();
            AuthCommand.Handle(["status", "--provider", "gemini"], stderr);
            var output = stderr.ToString();

            Assert.Contains("configured via config", output);
            Assert.Contains("provider 'gemini'", output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", previousKey);
            ConfigLoader.InvalidateCache();
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void AuthStatus_ReportsEnvVar()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        var previousKey = Environment.GetEnvironmentVariable("XAI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("XAI_API_KEY", "env-override");
            Directory.SetCurrentDirectory(tempDir);

            var stderr = new StringWriter();
            AuthCommand.Handle(["status", "--provider", "grok"], stderr);
            var output = stderr.ToString();

            Assert.Contains("environment variable", output);
            Assert.DoesNotContain("env-override", output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("XAI_API_KEY", previousKey);
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void AuthLogout_RemovesOnlySelectedCredentials()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousKey = Environment.GetEnvironmentVariable("XAI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("XAI_API_KEY", null);
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();
            CredentialStore.Write("grok", "grok-key");
            CredentialStore.Write("gemini", "gemini-key");

            Assert.True(CredentialStore.Exists("grok"));
            Assert.True(CredentialStore.Exists("gemini"));

            var stderr = new StringWriter();
            AuthCommand.Handle(["logout", "--provider", "grok"], stderr);
            var output = stderr.ToString();

            Assert.False(CredentialStore.Exists("grok"));
            Assert.True(CredentialStore.Exists("gemini"));
            Assert.Contains("cleared", output);
            Assert.Contains("provider 'grok'", output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("XAI_API_KEY", previousKey);
            ConfigLoader.InvalidateCache();
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void AuthLogout_NoopWhenNoCredentials()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        try
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();

            var stderr = new StringWriter();
            AuthCommand.Handle(["logout", "--provider", "gemini"], stderr);
            var output = stderr.ToString();

            Assert.Contains("no config entry found for provider 'gemini'", output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            ConfigLoader.InvalidateCache();
            TryDeleteDirectory(tempDir);
        }
    }

    [Fact]
    public void AuthStatus_UnknownProviderThrows()
    {
        var stderr = new StringWriter();

        var ex = Assert.Throws<CommandException>(() => AuthCommand.Handle(["status", "--provider", "unknown"], stderr));

        Assert.Contains("unknown provider 'unknown'", ex.Message);
    }

    [Fact]
    public void AuthStatus_RequiresProviderFlag()
    {
        var stderr = new StringWriter();

        var ex = Assert.Throws<CommandException>(() => AuthCommand.Handle(["status"], stderr));

        Assert.Equal("--provider is required", ex.Message);
    }

    [Fact]
    public void CredentialResolution_UnknownProviderThrows()
    {
        var stderr = new StringWriter();

        var ex = Assert.Throws<CommandException>(() => Credentials.Resolve("unknown", stderr));

        Assert.Contains("unknown provider 'unknown'", ex.Message);
    }

    [Fact]
    public void CredentialResolution_MissingSelectedProviderThrows()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var workDir = Path.Combine(tempDir, "work");
        Directory.CreateDirectory(workDir);
        var previousHome = Environment.GetEnvironmentVariable("SEARCHUB_CONFIG_HOME");
        var previousKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var previousCwd = Directory.GetCurrentDirectory();
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", tempDir);
            ConfigLoader.InvalidateCache();
            // cwd is a subdirectory without config.json so local lookup won't match
            Directory.SetCurrentDirectory(workDir);

            var stderr = new StringWriter();
            var ex = Assert.Throws<CommandException>(() => Credentials.Resolve("gemini", stderr));

            Assert.Contains("GEMINI_API_KEY is not set for provider 'gemini'", ex.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEARCHUB_CONFIG_HOME", previousHome);
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", previousKey);
            ConfigLoader.InvalidateCache();
            Directory.SetCurrentDirectory(previousCwd);
            TryDeleteDirectory(tempDir);
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // Best-effort cleanup
        }
    }
}
