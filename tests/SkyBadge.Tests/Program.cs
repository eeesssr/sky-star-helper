using System.IO;
using System.Windows;
using System.Windows.Input;
using SkyBadge.Models;
using SkyBadge.Services;
using SkyBadge.ViewModels;

namespace SkyBadge.Tests;

// dotnet run --project tests/SkyBadge.Tests -c Release
internal static class Program
{
    private const string Url = "https://sky.thatg.co/?s=";
    private static int _passed;

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
        Console.WriteLine($"PASS {++_passed} {name}");
    }

    [STAThread]
    private static int Main()
    {
        var root = Directory.CreateTempSubdirectory("SkyBadge.Tests-").FullName;
        var previous = Environment.CurrentDirectory;
        AppContext.SetData("SkyBadge.LocalRoot", Path.Combine(root, "A"));
        Environment.SetEnvironmentVariable("SKY_BADGE_SETTINGS", Path.Combine(root, "settings.json"));
        Environment.SetEnvironmentVariable("SKY_BADGE_DIR", Path.Combine(root, "runtime"));
        Environment.CurrentDirectory = root;
        try
        {
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            AppServices.Debug.SetEnabled(true);
            AppServices.Initialize();
            VerifyInput();
            var model = BadgePageViewModel.Shared;
            VerifyStorage(model, root);
            VerifyPreview(model);
            Console.WriteLine($"Passed {_passed} checks");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            Environment.CurrentDirectory = previous;
            Directory.Delete(root, recursive: true);
        }
    }

    private static void VerifyInput()
    {
        foreach (var key in Enumerable.Range(0, 10).SelectMany(i => new[] { Key.D0 + i, Key.NumPad0 + i })
                     .Append(Key.A).Append(Key.F3))
        {
            var text = HotkeyGesture.Format(ModifierKeys.Control, key);
            Check(HotkeyGesture.TryParse(text, out var g, out _) && g.Key == key
                && g.Modifiers == ModifierKeys.Control, $"key roundtrip {text}");
        }
        Check(!HotkeyGesture.TryParse("Ctrl+invalid+A", out _, out _), "unknown modifier");
        Check(!LinksService.CheckUrl("https://example.invalid/sky.thatg.co?s=demo").ok, "hostname");
        Check(!LinksService.CheckUrl(Url).ok && !LinksService.CheckUrl(Url + "%20").ok, "empty payload");
        Check(LinksService.CheckUrl("https://sky.thatg.co/?u=1&s=demo").ok, "parameter order");
        Check(!LinksService.ParseText("# added:-1\nExample\n" + Url + "time").Single().AddedKnown, "bad date");
        var logger = new Logger();
        logger.Log("import " + Url + "private&u=4321 " + Url + "second");
        var line = logger.Snapshot().Single().Text;
        Check(!line.Contains("private") && !line.Contains("4321") && !line.Contains("second"), "log redaction");
    }

    private static void VerifyStorage(BadgePageViewModel vm, string root)
    {
        void Add(string name, string key)
        {
            vm.AddName = name;
            vm.AddUrl = Url + key;
            Check(vm.Add(), "add " + key);
        }
        var primary = AppPaths.BadgesPath;
        Check(Path.GetDirectoryName(primary) == Path.Combine(root, "A"), "isolated storage");
        File.WriteAllText(primary, "# 光遇徽章助手 —— 徽章列表\r\n# 在程序界面里添加/删除即可，一般不需要手改这个文件\r\n\r\n");
        vm.LoadBadges();
        Check(vm.DataReady && vm.Items.Count == 0, "Windows empty template");
        Add("《晨岛》", "one");
        Add("雨林", "two");
        vm.LoadBadges();
        Check(vm.Items[0].Name == "《晨岛》", "name punctuation");

        var original = File.ReadAllText(primary);
        var fallback = Path.Combine(root, "badges.txt");
        File.WriteAllText(fallback, "unrelated");
        using (File.Open(primary, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            vm.LoadBadges();
            Check(!vm.DataReady && vm.Items.Count == 2 && !vm.Add(), "locked list is read-only");
        }
        vm.CheckExternalChange();
        Check(vm.DataReady && vm.Items.Count == 2 && File.ReadAllText(fallback) == "unrelated", "no CWD fallback");
        File.WriteAllText(primary, "SKYBADGE1\nincomplete");
        vm.CheckExternalChange();
        Check(!vm.DataReady && vm.Items.Count == 2, "broken file preserves last snapshot");
        File.WriteAllText(primary, "Good\n" + Url + "first\ntruncated");
        vm.CheckExternalChange();
        Check(!vm.DataReady && File.ReadAllText(primary).EndsWith("truncated"), "partial file never rewritten");
        File.WriteAllText(primary, original);
        vm.CheckExternalChange();
        Check(vm.DataReady && vm.Items.Count == 2, "reload after repair");
        var old = new LinksService();
        var snapshot = old.Load();
        vm.EditCommand.Execute(vm.Items[0]);
        vm.EditName = "stale";
        var other = new LinksService();
        var version = other.Load().book.Entries;
        version[0].Name = "external";
        other.Save(version);
        var refused = false;
        try { old.Save(snapshot.book.Entries); }
        catch (IOException) { refused = true; }
        Check(refused && new LinksService().Load().book.Entries[0].Name == "external", "stale snapshot blocked");
        vm.LoadBadges();
        Check(!vm.SaveEdit() && vm.Items[0].Name == "external", "edit detached by reload");
        vm.EndEdit();

        var a = vm.Items[0];
        var b = vm.Items[1];
        a.IsSelected = true;
        vm.CreateGroup("alpha");
        a.IsSelected = false;
        b.IsSelected = true;
        vm.CreateGroup("beta");
        a.IsSelected = true;
        var choices = vm.GroupMembershipOptions().ToDictionary(x => x.Id, x => x.Checked);
        Check(choices.Count == 2 && choices.Values.All(x => x is null), "mixed selection");
        vm.SetSelectionGroups(choices);
        Check(vm.ListGroups().All(g => g.Count == 1), "unchanged groups retained");
        choices[vm.ListGroups()[0].Id] = true;
        vm.SetSelectionGroups(choices);
        Check(vm.ListGroups().Select(g => g.Count).SequenceEqual([2, 1]), "only requested group updated");

        var second = Directory.CreateDirectory(Path.Combine(root, "B")).FullName;
        File.WriteAllText(Path.Combine(second, "groups.json"), """[{"Name":"from B","BadgeIds":[]}]""");
        AppPaths.SetUserDataDir(second);
        Check(vm.ListGroups().Single().Name == "from B" && vm.SelectedCount == 0, "switch reloads groups");
        vm.CreateGroup("new", false);
        Check(new BadgeGroupStore().Load().Select(g => g.Name).SequenceEqual(["from B", "new"]), "preserve destination groups");
        var concurrent = new BadgeGroupStore();
        var staleGroups = concurrent.Load();
        vm.CreateGroup("newer", false);
        refused = false;
        try { concurrent.Save(staleGroups); }
        catch (IOException) { refused = true; }
        Check(refused && new BadgeGroupStore().Load().Count == 3, "concurrent group update retained");
        var e = vm.Items[0];
        vm.EditCommand.Execute(e);
        vm.EditName = "renamed";
        Check(vm.SaveEdit() && AppServices.History.For(e.Id).Count == 1, "save revision");
        var trash = Path.Combine(second, "recent-deleted.json");
        File.WriteAllText(trash, "[]");
        vm.EditCommand.Execute(e);
        using (File.Open(trash, FileMode.Open, FileAccess.Read, FileShare.None))
            Check(!vm.DeleteEdit() && vm.Items.Contains(e) && vm.Trash.Count == 0, "archive failure cancels deletion");
        using (File.Open(AppPaths.BadgesPath, FileMode.Open, FileAccess.Read, FileShare.None))
            Check(!vm.DeleteEdit() && vm.Items[0] == e, "failed main write preserves position");
        Check(new LinksService().Load().book.Count == 2 && AppServices.Deleted.Snapshot().Count == 0, "failed delete rolled back");
        Check(vm.DeleteEdit() && AppServices.Deleted.Snapshot().Count == 1, "archive persisted");
        vm.RestoreTrashCommand.Execute(vm.Trash.Single());
        Check(vm.Items.Count == 2 && AppServices.Deleted.Snapshot().Count == 0, "restore");
        vm.EditCommand.Execute(vm.Items.Single(item => item.Id == e.Id));
        Check(vm.DeleteEdit(), "delete again");
        vm.PurgeTrashCommand.Execute(vm.Trash.Single());
        vm.CompletePurge();
        Check(AppServices.Deleted.Snapshot().Count == 0 && AppServices.History.For(e.Id).Count == 0, "purge revisions");
        vm.ImportText = $"bad | https://example.invalid/\nempty | {Url}\ngood | https://sky.thatg.co/?u=1&s=ok";
        Check(vm.CommitImport() && vm.Items.Count == 2 && vm.Items.Last().Name == "good", "batch URL validation");
        Check(!Directory.EnumerateFiles(second, "*.tmp").Any(), "temporary files cleared");
    }

    private static void VerifyPreview(BadgePageViewModel vm)
    {
        var e = vm.Items[0];
        e.CooldownSeconds = 60;
        var before = AppServices.Usage.Get(e.Id);
        Check(vm.UseBadgeAsync(e).GetAwaiter().GetResult() && e.ShownUseCount == before + 1, "preview");
        Check(e.Tick() && e.IsCooling && AppServices.Usage.Get(e.Id) == before, "preview count stays in memory");
        Thread.Sleep(1050);
        Check(e.Tick() && !e.Celebrating, "cycle ends without a rendered control");
        e.AutoMode = 1;
        e.ToggleAuto();
        Check(e.TakeAutoFire(DateTime.Now), "initial scheduled preview");
        e.ToggleAuto();
        e.FinishPausedRequest();
        e.ToggleAuto();
        Check(e.TakeAutoFire(DateTime.Now.AddMinutes(1)), "paused callback releases latch");
        e.StopAuto();
        Check(!AppServices.Coordinator.InjectEntryAsync(e).GetAwaiter().GetResult(), "preview blocks service");
    }
}
