using Mnemo.Infrastructure.Llm;

namespace Mnemo.Tests.Llm;

public sealed class LlmKeyStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "mnemo-tests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, LlmKeyStore.FileName);

    [Fact]
    public void Load_WithoutFile_HasNoKeys()
    {
        Assert.Equal(LlmKeys.None, new LlmKeyStore(FilePath).Load());
    }

    [Fact]
    public void Save_TrimsTheKeysAndKeepsThemForTheNextStart()
    {
        new LlmKeyStore(FilePath).Save(new LlmKeys("  gemini-key \n", "groq-key"));

        Assert.Equal(new LlmKeys("gemini-key", "groq-key"), new LlmKeyStore(FilePath).Load());
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Save_OnLinux_OnlyTheOwnerCanReadTheFile()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        new LlmKeyStore(FilePath).Save(new LlmKeys("gemini-key", ""));
        new LlmKeyStore(FilePath).Save(new LlmKeys("otra", ""));

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(FilePath));
    }

    [Fact]
    public void Save_ReplacesWhatWasLoaded()
    {
        var store = new LlmKeyStore(FilePath);
        store.Save(new LlmKeys("vieja", ""));
        Assert.Equal("vieja", store.Load().GeminiApiKey);

        store.Save(new LlmKeys("nueva", ""));

        Assert.Equal("nueva", store.Load().GeminiApiKey);
    }

    [Fact]
    public void Load_UnreadableFile_HasNoKeys()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{roto");

        Assert.Equal(LlmKeys.None, new LlmKeyStore(FilePath).Load());
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
