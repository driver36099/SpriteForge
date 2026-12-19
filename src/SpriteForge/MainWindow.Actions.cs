using Microsoft.Win32;
using static SpriteForge.Core.Localization;
using SpriteForge.Core;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace SpriteForge;

public partial class MainWindow
{
    async void Primary(object sender, RoutedEventArgs e)
    {
        if (!vm.Editable) return;
        await Guard(async () =>
        {
            if (vm.Missing) await Repair();
            else if (vm.HasApp && !vm.Offer) await Launch();
            else await Build();
        });
    }
    async void Secondary(object s, RoutedEventArgs e)
    {
        if (!vm.Editable) return;
        if (vm.Offer) await Guard(Launch); else await Guard(Locate);
    }
    async Task Launch()
    {
        if (vm.Current is not { } current || vm.Locked || vm.Busy) return;
        vm.Locked = true; vm.Refresh(); FooterHint.Text = Tr("Opening");
        try
        {
            await Task.Run(async () =>
            {
                if (InstallationDetection.VersionAt(current.Exe) == null) throw new FileNotFoundException("Invalid executable or data folder.", current.Exe);
                if (current.Managed)
                {
                    InstallationService.RequireOwner(current);
                    if (!InstallationService.Matches(current.Folder, current.Files.Single(f => f.Path.Equals("aseprite.exe", StringComparison.OrdinalIgnoreCase))))
                        throw new ForgeException(Tr("ExeChanged"), Tr("ExeChangedHelp"));
                }
                await Processes.Launch(current);
            });
            log.Success("Aseprite opened.");
            Close();
        }
        finally { vm.Locked = false; vm.Refresh(); FooterHint.Text = ""; }
    }
    void Later(object sender, RoutedEventArgs e)
    {
        vm.Options.RemindAfter = DateTimeOffset.UtcNow.AddHours(24); Persist();
        FooterHint.Text = Tr("Tomorrow");
    }
    async Task Build(string? requested = null)
    {
        if (vm.External || vm.Busy) return;
        var current = vm.Current;
        bool done = false;
        await Operation(current == null ? Tr("Installing") : requested == current.Tag ? Tr("Repairing") : Tr("Updating"), 0, async ct =>
        {
            var service = new DependencyService(api, log, Report);
            var plan = await Task.Run(() => service.Check(vm.Options, current, requested, ct), ct);
            var r = plan.Recipe.Release;
            if (current != null && Release.Parse(current.Version) > Release.Parse(r.Tag)) throw new ForgeException(Tr("NewerInstalled"), Tr("NewerInstalledHelp"));
            vm.Network = "Online"; if (requested == null) vm.Latest = r;
            UpdatePreview();
            bool updating = current != null && Release.Parse(current.Version) < Release.Parse(r.Tag);
            if (updating) _ = LoadNotes(1);
            if (!await ReviewBuild(plan, updating)) return;
            buildRelease = r;
            BuildNotes.Visibility = Visibility.Visible;
            stopwatch.Restart();
            var options = vm.Options;
            var dest = vm.Folder;
            options.ResumeTag = r.Tag; Persist();
            try
            {
                vm.Current = await Task.Run(async () =>
                {
                    var work = Paths.Scratch(Paths.Build);
                    try
                    {
                        string bin = await service.Build(plan, options, work, ct);
                        string[] dependencies = ["MSVC x64 (VS 2022)", "Windows SDK 10.0.26100.0", "CMake", "Ninja", "Skia " + plan.Recipe.SkiaTag, plan.Recipe.Source.Digest!];
                        return await installs.Install(bin, dest, r.Tag, dependencies, current, ct);
                    }
                    finally
                    {
                        try
                        {
                            if (!options.KeepBuild) Paths.RemoveWork(work);
                            if (options.CleanTemp)
                                foreach (var f in Paths.WorkFolders(Paths.Temp)) Paths.RemoveWork(f);
                        }
                        catch (Exception ex) { log.Warn("Temporary files could not be removed. " + ex.Message); }
                    }
                }, ct);
                done = true;
                options.Install = vm.Current.Folder; options.RemindAfter = default; options.IgnoredPath = null;
                options.ResumeTag = null; Persist();
            }
            catch (RestartRequired) { throw; }
            catch { options.ResumeTag = null; Persist(); throw; }
        });
        if (done && !lifetime.IsCancellationRequested) ShowInstalled(current);
    }
    internal async Task<bool> ReviewBuild(BuildPlan plan, bool updating)
    {
        var release = plan.Recipe.Release;
        string preview = updating ? UpdateSummary(release) : "";
        string answer = await Ask(Tr(updating ? "ReviewUpdate" : "ReviewInstall"), preview + plan.Summary(vm.Folder),
            ["Cancel", "ReadEula", "BuildAseprite"], "https://github.com/aseprite/aseprite/blob/" + release.Tag + "/EULA.txt");
        return answer == "BuildAseprite";
    }

    internal void ShowInstalled(Installation? previous)
    {
        log.Success("Installed " + vm.Version);
        FooterHint.Text = Tr("Done");
        if (previous != null && vm.Current != null && Release.Parse(previous.Version) < Release.Parse(vm.Version))
            ShowNotes(vm.Current.Tag);
        else Screen(Home);
    }
    internal async Task Operation(string title, int stage, Func<CancellationToken, Task> run)
    {
        if (vm.Busy) return;
        vm.Busy = true; vm.Refresh(); operation = new CancellationTokenSource();
        FooterHint.Text = ""; CancelButton.IsEnabled = true; CancelButton.Content = Tr("Cancel");
        OperationTitle.Text = title; previousStep = -1; firstStage = stage;
        last = new(stage); stopwatch.Restart(); Screen(ProgressPage); Paint(); log.Info(title);
        try { await run(operation.Token); }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
            FooterHint.Text = Tr("Cancelled"); log.Warn("Cancelled by user.");
        }
        finally
        {
            stopwatch.Stop(); operation.Dispose(); operation = null;
            BuildNotes.Visibility = Visibility.Collapsed;
            buildRelease = null;
            vm.Busy = false; Refresh(); Screen(Home);
            if (closeWhenDone) Close();
        }
    }
    void CancelOperation(object s, RoutedEventArgs e)
    {
        CancelButton.Content = Tr("Stopping"); CancelButton.IsEnabled = false;
        operation?.Cancel();
        log.Warn("Stopping. If Microsoft setup is open, close it from its own window.");
    }
    async Task Repair()
    {
        if (vm.Current is not { Managed: true } app) return;
        bool resolved = false, finished = false;
        await Operation(Tr("Repairing"), 6, async ct =>
        {
            resolved = await Task.Run(() => installs.RepairFromCache(app, ct), ct);
            finished = true;
        });
        if (!finished) return;
        if (resolved) FooterHint.Text = Tr("Verified");
        else await Build(app.Tag);
    }
    async Task Locate()
    {
        if (vm.Managed) return;
        string answer = await Ask(Tr("Locate"), Tr("LocateHint"), "Cancel", "ChooseFolder", "ChooseFile");
        string? path = null;
        if (answer == "ChooseFile")
        {
            var dialog = new OpenFileDialog { Title = Tr("Locate"), Filter = Tr("ExeFilter") };
            if (dialog.ShowDialog(this) == true) path = dialog.FileName;
        }
        else if (answer == "ChooseFolder") path = Pick(Tr("Locate"), vm.Folder);
        if (path == null) return;
        var found = await Task.Run(() => InstallationDetection.Locate(path));
        Store.Write(Paths.Manifest, found); vm.Options.IgnoredPath = null;
        vm.Current = found; Persist(); Screen(Home); log.Success("Located external installation.");
    }
    string? Pick(string title, string current)
    {
        var dialog = new OpenFolderDialog { Title = title, Multiselect = false };
        if (Directory.Exists(current)) dialog.InitialDirectory = current;
        return dialog.ShowDialog(this) == true ? dialog.FolderName : null;
    }
    async void ChangeInstall(object sender, RoutedEventArgs e) => await Guard(ChangePath);
    async Task ChangePath()
    {
        if (!vm.CanChange) return;
        var picked = Pick(Tr("PickEmpty"), vm.Folder);
        if (picked == null || Paths.Same(picked, vm.Folder)) return;
        var dir = Paths.Destination(picked);
        if (Directory.EnumerateFileSystemEntries(dir).Any()) throw new ForgeException(Tr("FilledFolder"), Tr("FilledFolderHelp"));
        if (Paths.Same(dir, vm.Options.Cache) || Paths.Below(dir, vm.Options.Cache)) throw new ForgeException(Tr("Overlap"), Tr("OverlapHelp"));
        if (vm.Current is { Managed: true } old)
        {
            if (await Ask(Tr("MoveTitle"), Tr("MoveInfo", dir), "Cancel", "Continue") != "Continue") return;
            await Operation(Tr("Moving"), 7, async ct => vm.Current = await Task.Run(() => installs.Move(old, dir, ct), ct));
            if (!Paths.Same(vm.Folder, dir)) return;
            ShortcutService.Remove(true, vm.Current);
        }
        vm.Options.Install = dir; Persist(); FooterHint.Text = Tr("SavedFolder");
    }
    async void RunOption(string action)
    {
        if (prompt != null || vm.Busy || vm.Locked) return;
        await Guard(() => Option(action));
    }
    async Task Option(string action)
    {
        var app = vm.Current;
        switch (action)
        {
            case "back": Screen(Home); break;
            case "save": Persist(); break;
            case "open": OpenFolder(vm.Folder); break;
            case "change": await ChangePath(); break;
            case "cache":
                if (Pick(Tr("PickCache"), vm.Options.Cache) is string cache)
                {
                    if (Paths.Same(cache, vm.Folder) || Paths.Below(vm.Folder, cache) || Paths.Below(Paths.Build, cache) ||
                        Paths.Same(cache, Paths.Build) || cache.StartsWith('\\')) throw new ForgeException(Tr("CacheConflict"), Tr("CacheConflictHelp"));
                    Paths.Writable(cache);
                    vm.Options.Cache = cache; Persist(); await Sizes();
                }
                break;
            case "desktop":
            case "start":
                if (app?.Managed == true) { ShortcutService.Create(app, action == "desktop"); FooterHint.Text = Tr("ShortcutCreated"); }
                break;
            case "check": await CheckUpdates(true); break;
            case "locate": await Locate(); break;
            case "verify":
                if (app == null) break;
                if (app.Managed)
                {
                    await Operation(Tr("Verifying"), 8, async ct => { await Task.Run(() => installs.Verify(app, ct), ct); FooterHint.Text = Tr("AllVerified"); });
                }
                else
                {
                    await Task.Run(() => InstallationDetection.Locate(app.Exe));
                    await Ask(Tr("External"), Tr("ExternalVerified"), "OK");
                }
                break;
            case "restore":
                if (app?.Managed == true && InstallationService.Previous(app) is { } previous &&
                    await Ask(Tr("RestoreTitle", previous.Saved.Version), Tr("RestoreInfo"), "Cancel", "Continue") == "Continue")
                    await Operation(Tr("Restoring"), 6, async ct => { vm.Current = await Task.Run(() => installs.Rollback(app, ct), ct); FooterHint.Text = Tr("Restored"); });
                break;
            case "repair": await Repair(); break;
            case "forget":
                if (vm.External && await Ask(Tr("ForgetTitle"), Tr("ForgetInfo"), "Cancel", "Forget") == "Forget")
                {
                    vm.Options.IgnoredPath = app!.Folder;
                    File.Delete(Paths.Manifest); vm.Current = null; Persist(); Screen(Home);
                }
                break;
            case "uninstall":
                if (app?.Managed == true)
                {
                    var bytes = await Task.Run(() => InstallationService.Reclaimable(app) + (InstallationService.Previous(app) is { } b ? Paths.Size(b.Work) : 0));
                    if (await Ask(Tr("UninstallTitle"), Tr("UninstallInfo", UiSize(bytes), app.Folder), "Cancel", "Uninstall") != "Uninstall") return;
                    await Exclusive(async () => { await Task.Run(() => installs.Uninstall(app)); vm.Current = null; ShortcutService.Remove(); });
                    Screen(Home); FooterHint.Text = Tr("Uninstalled");
                    if (await Ask(Tr("CleanupTitle"), Tr("CleanupInfo"), "KeepFiles", "ReviewStorage") == "ReviewStorage") ShowSettings(2);
                }
                break;
            case "logs": OpenFolder(Paths.Logs); break;
            case "export": await Export(); break;
            case "sizes": await Sizes(); break;
            case "clearcache": case "clearbuild": case "clearbackup": await Clean(action); break;
            case "releases": OpenLink("https://github.com/driver36099/SpriteForge/releases/latest"); break;
            case "repository": OpenLink("https://github.com/aseprite/aseprite"); break;
            case "eula": OpenLink("https://github.com/aseprite/aseprite/blob/main/EULA.txt"); break;
            case "licenses":
                string Read(string suffix)
                {
                    var asm = typeof(App).Assembly;
                    using var reader = new StreamReader(asm.GetManifestResourceStream(asm.GetManifestResourceNames().Single(n => n.EndsWith(suffix)))!);
                    return reader.ReadToEnd();
                }
                await Ask(Tr("Licenses"), string.Join("\n\n", new[] { "THIRD_PARTY_NOTICES.md", "OFL.txt", "Dotnet-MIT.txt", "WindowsDesktop-MIT.txt", "Dotnet-Third-Party.txt" }.Select(Read)), "OK");
                break;
            case "launcher":
                var updater = new LauncherUpdateService(api, log, Report);
                var release = await updater.Check(lifetime.Token);
                if (release == null) await Ask("SpriteForge", Tr("UpToDate"), "OK");
                else if (await Ask("SpriteForge " + release.Number, LauncherNotes(release), "Cancel", "Update") == "Update")
                {
                    await Exclusive(() => Task.Run(() => updater.Start(release, lifetime.Token)));
                    Close();
                }
                break;
        }
    }
    async Task Exclusive(Func<Task> action)
    {
        vm.Locked = true; vm.Refresh(); Body.IsEnabled = false;
        try { await action(); }
        finally { Body.IsEnabled = true; vm.Locked = false; Refresh(); }
    }
    static void OpenFolder(string path)
    {
        if (!Directory.Exists(path)) throw new DirectoryNotFoundException(path);
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")) { UseShellExecute = false, ArgumentList = { path } });
    }
    async Task Export()
    {
        var dialog = new SaveFileDialog { FileName = "SpriteForge-diagnostics.zip", Filter = Tr("ZipFilter") };
        if (dialog.ShowDialog(this) != true) return;
        await Task.Run(() =>
        {
            using var output = new FileStream(dialog.FileName, FileMode.Create, FileAccess.Write);
            using var zip = new ZipArchive(output, ZipArchiveMode.Create);
            foreach (string file in Directory.EnumerateFiles(Paths.Logs, "SpriteForge-*.log"))
            {
                using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var item = zip.CreateEntry(Path.GetFileName(file)).Open();
                input.CopyTo(item);
            }
        });
        FooterHint.Text = Tr("Exported");
    }
    static long BuildBytes() => Paths.WorkFolders(Paths.Build).Sum(Paths.Size);
    static long DownloadBytes(string dir) => DownloadService.CacheFiles(dir).Sum(f => new FileInfo(f).Length);
    int sizeRequest;
    async Task Sizes()
    {
        int request = ++sizeRequest;
        var app = vm.Current; string cache = vm.Options.Cache;
        var backup = InstallationService.Previous(app);
        settingsView.Sizes(null, null, null, null, backup != null);
        if (settingsView.Active == 3) return;
        var data = await Task.Run(() =>
        {
            long Size(Func<long> size) { try { return size(); } catch (Exception) { return -1; } }
            return (installed: Size(() => app == null ? 0 : app.Managed ? app.Size : Paths.Size(app.Folder)), cache: Size(() => DownloadBytes(cache)),
                build: Size(BuildBytes), backup: Size(() => backup == null ? 0 : Paths.Size(backup.Work)));
        });
        if (request == sizeRequest && !lifetime.IsCancellationRequested)
            settingsView.Sizes(data.installed, data.cache, data.build, data.backup, backup != null);
    }
    async Task Clean(string action)
    {
        var app = vm.Current; string cache = vm.Options.Cache;
        string title = Tr(action switch { "clearcache" => "ClearCacheTitle", "clearbuild" => "ClearBuildTitle", _ => "ClearBackupTitle" });
        long bytes = await Task.Run(() => action switch { "clearcache" => DownloadBytes(cache), "clearbuild" => BuildBytes(), _ => InstallationService.Previous(app) is { } snap ? Paths.Size(snap.Work) : 0 });
        if (bytes == 0) { await Ask(Tr("Storage"), Tr("NothingToDelete"), "OK"); return; }
        string message = Tr("ClearInfo", UiSize(bytes));
        if (action == "clearbackup") message += "\n\n" + Tr("ClearBackupWarning");
        if (await Ask(title, message, "Cancel", "Remove") != "Remove") return;
        await Exclusive(() => Task.Run(() =>
        {
            if (action == "clearcache") foreach (string f in DownloadService.CacheFiles(cache)) File.Delete(f);
            if (action == "clearbuild") foreach (string f in Paths.WorkFolders(Paths.Build)) Paths.RemoveWork(f);
            if (action == "clearbackup" && app != null) InstallationService.ClearBackup(app);
        }));
        await Sizes();
    }
}
