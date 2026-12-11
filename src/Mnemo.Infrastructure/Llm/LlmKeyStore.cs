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
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(cleaned));
            File.Move(temporaryPath, filePath, overwrite: true);
            _cached = cleaned;
        }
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
