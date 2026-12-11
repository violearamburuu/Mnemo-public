using System.Text.Json;

namespace Mnemo.Infrastructure.Llm;

public sealed class LlmKeyStore(string filePath)
{
    public const string FileName = "llm-keys.json";

    private readonly Lock _lock = new();
    private LlmKeys? _cached;

    public LlmKeys Load()
    {
        lock (_lock)
        {
            return _cached ??= ReadFile();
        }
    }

    public void Save(LlmKeys keys)
    {
        var cleaned = new LlmKeys(keys.GeminiApiKey.Trim(), keys.GroqApiKey.Trim());
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            // Write then move, so a crash mid-write never leaves a half-written file that loses both keys.
            var temporaryPath = filePath + ".tmp";
            WritePrivately(temporaryPath, JsonSerializer.Serialize(cleaned));
            File.Move(temporaryPath, filePath, overwrite: true);
            _cached = cleaned;
        }
    }

    private static void WritePrivately(string path, string content)
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            // The data folder is a bind mount on the server: other users of the host must not read the keys.
            // UnixCreateMode only applies to a new file, hence the delete below.
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        File.Delete(path);
        using var writer = new StreamWriter(path, new System.Text.UTF8Encoding(false), options);
        writer.Write(content);
    }

    private LlmKeys ReadFile()
    {
        if (!File.Exists(filePath))
        {
            return LlmKeys.None;
        }

        try
        {
            return JsonSerializer.Deserialize<LlmKeys>(File.ReadAllText(filePath)) ?? LlmKeys.None;
        }
        catch (JsonException)
        {
            return LlmKeys.None;
        }
    }
}
