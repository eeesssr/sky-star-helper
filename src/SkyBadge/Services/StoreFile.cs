using System.IO;
using System.Text;
using System.Text.Json;

namespace SkyBadge.Services;

/// <summary>只有文件确实不存在才视为首次使用。读取失败必须交给调用方处理。</summary>
internal static class StoreFile
{
    internal static string? Read(string path)
    {
        try { return File.ReadAllText(path, new UTF8Encoding(false, true)); }
        catch (FileNotFoundException) { return null; }
    }

    internal static T ReadProtected<T>(string path) where T : class, new()
    {
        return ParseProtected<T>(Read(path), path);
    }

    internal static T ParseProtected<T>(string? raw, string path) where T : class, new()
    {
        if (raw is null) return new T();
        return JsonSerializer.Deserialize<T>(BadgeCipher.Open(raw))
            ?? throw new InvalidDataException($"{Path.GetFileName(path)} 内容无效。");
    }

    internal static void WriteProtected<T>(string path, T value)
        => Write(path, BadgeCipher.Protect(JsonSerializer.Serialize(value)));

    internal static void Write(string path, string content, Action? beforeCommit = null)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(Encoding.UTF8.GetBytes(content));
                file.Flush(flushToDisk: true);
            }
            beforeCommit?.Invoke();
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); } catch (IOException) { }
        }
    }
}
