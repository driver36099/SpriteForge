using SpriteForge.Core;

static class Lifecycle
{
    static void Check(bool ok, string text)
    {
        if (!ok) throw new Exception(text);
        Console.WriteLine("PASS  " + text);
    }
    public static async Task Run(string root)
    {
        Paths.Root = root;
        using var log = new ForgeLog();
        log.Line += Console.WriteLine;
        var work = Directory.EnumerateDirectories(Paths.Build, "sf-*").First(Paths.IsScratch);
        string bin = Path.Combine(work, "out", "bin");
        var tag = "v" + InstallationDetection.Locate(bin).Version;
        var svc = new InstallationService(log, _ => { });
        foreach (string dest in new[] { Paths.DefaultInstall, Path.Combine(root, "Édition pixélisée (test) & art", "Aseprite") })
        {
            if (Directory.Exists(dest) || File.Exists(Paths.Manifest)) throw new IOException("Test target in use.");
            var app = await svc.Install(bin, dest, tag, ["Integration test"], null, default);
            Check(app.Files.Length > 100 && app.Files.All(f => InstallationService.Matches(dest, f)), "Installed and verified " + dest + " (" + app.Files.Length + " files)");
            ShortcutService.TestFolder = Path.Combine(root, "Shortcuts");
            ShortcutService.Create(app, true); ShortcutService.Create(app, false);
            Check(Directory.GetFiles(ShortcutService.TestFolder, "*.lnk", SearchOption.AllDirectories).Length == 2, "Desktop and Start Menu shortcut generation in isolation");
            ShortcutService.Remove();
            Check(Directory.GetFiles(ShortcutService.TestFolder, "*.lnk", SearchOption.AllDirectories).Length == 0, "Shortcut cleanup");
            string project = Path.Combine(dest, @"data\palettes\personal.aseprite");
            File.WriteAllText(project, "personal");
            File.Delete(Path.Combine(dest, "icudtl.dat"));
            Check(InstallationService.Damaged(app, default).Length == 1, "Missing resource detected");
            Check(await svc.RepairFromCache(app, default), "Repaired from a verified build");
            var external = InstallationDetection.Locate(app.Exe);
            Check(!external.Managed && external.Version == app.Version, "Locate external executable");
            try { svc.Uninstall(external); throw new Exception("External uninstall was not blocked"); } catch (ForgeException) { Console.WriteLine("PASS  External protection"); }
            var replacement = app with { Tag = "test-replacement" };
            await svc.Apply(app, replacement, bin, default);
            Check(InstallationService.Previous(replacement)?.Saved.Tag == tag, "Update transaction and snapshot (same binary)");
            var restored = await svc.Rollback(replacement, default);
            Check(restored.Tag == tag && File.ReadAllText(project) == "personal", "Rollback and preservation of personal files");
            using var cancel = new CancellationTokenSource();
            var interrupted = new InstallationService(log, p => { if (p.Stage == 7 && p.Fraction > 0) cancel.Cancel(); });
            try { await interrupted.Apply(restored, replacement, bin, cancel.Token); throw new Exception("Cancellation ignored."); }
            catch (OperationCanceledException) { }
            Check(Store.Read<Installation>(Paths.Manifest)!.Tag == tag && !File.Exists(Paths.Journal), "Cancelled transaction restored");
            await svc.Verify(restored, default);
            svc.Uninstall(restored);
            Check(!File.Exists(app.Exe) && File.ReadAllText(project) == "personal", "Uninstall preserved user files");
            File.Delete(project); Paths.EmptyParents(project, dest); Directory.Delete(dest);
        }
    }
}
