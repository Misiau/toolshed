using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ToolShed.Rag;

/// <summary>
/// Pamięć embeddingów na dysku: klucz = SHA-256 z (model + tekst fragmentu).
/// Kolejne uruchomienie liczy embeddingi tylko dla nowych albo zmienionych fragmentów: oszczędza limit darmowego planu.
/// </summary>
public sealed class EmbeddingCache
{
    private readonly string _path;
    private readonly Dictionary<string, float[]> _items;

    public EmbeddingCache(string path)
    {
        _path = path;
        _items = File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(path)) ?? new()
            : new();
    }

    public int Count => _items.Count;

    public static string Key(string model, string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(model + "\n" + text)));

    public bool TryGet(string key, out float[] vector) => _items.TryGetValue(key, out vector!);

    public void Set(string key, float[] vector) => _items[key] = vector;

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        File.WriteAllText(_path, JsonSerializer.Serialize(_items));
    }
}
