using System.IO;

namespace SkyBadge.Services;

public sealed class BadgeRevision
{
    public string BadgeId { get; set; } = string.Empty;
    public DateTime SavedAt { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? IconKey { get; set; }
    public int? CooldownSeconds { get; set; }
    public int? DurationSeconds { get; set; }
    public string? Hotkey { get; set; }
}

/// <summary>
/// 每个徽章保存过的旧版本。恢复时把当前内容也留在这里。
/// </summary>
public sealed class BadgeHistoryStore
{
    private const int MaxPerBadge = 100;
    private static string Path => System.IO.Path.Combine(AppPaths.UserDataDir, "badge-history.json");

    private static Dictionary<string, List<BadgeRevision>> Read()
    {
        var items = StoreFile.ReadProtected<Dictionary<string, List<BadgeRevision>>>(Path);
        if (items.Any(pair => !Guid.TryParse(pair.Key, out _) || pair.Value is null
            || pair.Value.Any(item => item is null || string.IsNullOrWhiteSpace(item.Url))))
            throw new InvalidDataException("历史记录损坏，已取消写入。");
        return new Dictionary<string, List<BadgeRevision>>(items, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<BadgeRevision> For(string badgeId) => Read().GetValueOrDefault(badgeId) ?? [];

    public void Push(BadgeRevision revision)
    {
        var items = Read();
        if (!items.TryGetValue(revision.BadgeId, out var list))
            items[revision.BadgeId] = list = [];
        list.Insert(0, revision);
        if (list.Count > MaxPerBadge)
            list.RemoveRange(MaxPerBadge, list.Count - MaxPerBadge);
        StoreFile.WriteProtected(Path, items);
    }

    public void Remove(string id)
    {
        var items = Read();
        if (items.Remove(id)) StoreFile.WriteProtected(Path, items);
    }
}
