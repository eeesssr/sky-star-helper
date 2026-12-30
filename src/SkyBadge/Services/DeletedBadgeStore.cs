using System.IO;

namespace SkyBadge.Services;

public sealed class DeletedBadge
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? IconKey { get; set; }
    public int UseCount { get; set; }
    public int? CooldownSeconds { get; set; }
    public int? DurationSeconds { get; set; }
    public string? Hotkey { get; set; }
    public DateTime AddedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public DateTime DeletedAt { get; set; }

    public string WhenText => DeletedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
}

/// <summary>
/// 最近删除。徽章从列表移出后留在这里，可以恢复。
/// </summary>
public sealed class DeletedBadgeStore
{
    private static string Path => System.IO.Path.Combine(AppPaths.UserDataDir, "recent-deleted.json");

    public IReadOnlyList<DeletedBadge> Snapshot() => Read();

    private static List<DeletedBadge> Read()
    {
        var items = StoreFile.ReadProtected<List<DeletedBadge>>(Path);
        foreach (var item in items)
        {
            if (item is null || !Guid.TryParse(item.Id, out var id) || string.IsNullOrWhiteSpace(item.Url))
                throw new InvalidDataException("最近删除记录损坏，已取消写入。");
            item.Id = id.ToString("D");
        }
        return items;
    }

    public void Add(DeletedBadge item)
    {
        var items = Read();
        items.RemoveAll(existing => existing.Id == item.Id);
        items.Insert(0, item);
        StoreFile.WriteProtected(Path, items);
    }

    public void Remove(DeletedBadge item)
    {
        var items = Read();
        if (items.RemoveAll(existing => existing.Id == item.Id && existing.DeletedAt == item.DeletedAt) == 0)
            throw new IOException("最近删除记录已变更，请重新载入。");
        StoreFile.WriteProtected(Path, items);
    }
}
