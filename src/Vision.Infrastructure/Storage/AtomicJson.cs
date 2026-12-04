using System.Text.Json;

namespace Vision.Infrastructure.Storage;

public static class AtomicJson
{
    private static readonly JsonSerializerOptions OPTIONS = new() { WriteIndented = true };

    public static T? Read<T>(string path) where T : class
    {
        if (!File.Exists(path)) return null;
        return JsonSerializer.Deserialize<T>(File.ReadAllBytes(path), OPTIONS)
            ?? throw new InvalidDataException($"JSON 文件内容为空：{path}");
    }

    public static void Write<T>(string path, T item)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, item, OPTIONS);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}
