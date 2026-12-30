using System.IO;
using System.Text.Json;

namespace SkyBadge.Services;

public sealed class BadgeGroup
{
    public string Id { get; set; } = Guid.NewGuid().ToString("D");
    public string Name { get; set; } = string.Empty;
    public List<string> BadgeIds { get; set; } = [];
}

public sealed class BadgeGroupStore
{
    private static string Path => System.IO.Path.Combine(AppPaths.UserDataDir, "groups.json");

    private string? _loadedPath;
    private string? _snapshot;

    public List<BadgeGroup> Load()
    {
        var path = Path;
        var raw = StoreFile.Read(path);
        var groups = StoreFile.ParseProtected<List<BadgeGroup>>(raw, path);
        if (groups.Any(group => group is null || string.IsNullOrWhiteSpace(group.Id)
            || string.IsNullOrWhiteSpace(group.Name) || group.BadgeIds is null)
            || groups.Select(group => group.Id).Distinct().Count() != groups.Count)
            throw new InvalidDataException("分组数据不完整，请检查 groups.json。");
        _loadedPath = path;
        _snapshot = raw;
        return groups;
    }

    public void Save(IEnumerable<BadgeGroup> groups)
    {
        var path = Path;
        var content = BadgeCipher.Protect(JsonSerializer.Serialize(groups));
        StoreFile.Write(path, content, () =>
        {
            if (path != _loadedPath || StoreFile.Read(path) != _snapshot)
                throw new IOException("分组文件已变更，已取消覆盖。");
        });
        _snapshot = content;
    }
}
