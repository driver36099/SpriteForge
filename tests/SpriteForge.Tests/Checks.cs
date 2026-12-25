using SpriteForge.Core;
using SpriteForge.Core.Games;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal static class Checks
{
    public static async Task Run()
    {
        int count = 0;
        void Expect(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("FAIL  " + name);
            Console.WriteLine("PASS  " + name); count++;
        }
        void Reject<T>(Action action, string name) where T : Exception
        {
            try { action(); } catch (T) { Expect(true, name); return; }
            throw new Exception("Expected rejection: " + name);
        }
        Directory.CreateDirectory(Paths.Root);
        using var log = new ForgeLog();
        var service = new InstallationService(log, _ => { });
        Release R(string tag, bool draft = false, bool pre = false) => new(tag, draft, pre, "", []);
        Expect(Release.Parse("v1.3.18.10") > Release.Parse("1.3.18.7"), "Numerical fourth component");
        Expect(Release.Parse("v1.4") == Release.Parse("1.4.0.0"), "Missing components normalize to zero");
        Expect(Release.Select([R("v1.1.1"), R("v2.0", true), R("v2.5", false, true), R("v1.3.18.7"), R("v1.5-beta2")]).Tag == "v1.3.18.7", "Stable releases only");
        var recent = R("v1.3.18.10") with { Body = "## Changes\n* Fixed `Paint` [#23](https://github.com/aseprite/aseprite/issues/23)\n  * Added **colors** &amp; *layers*" };
        var notes = NotesPage.From([R("v1.4", true), R("v1.4.1", false, true), R("v1.3.18.9"), R("1.3.18.10"), recent], "\"tag\"");
        Expect(notes.Items.Length == 2 && notes.Items.First().Text == recent.Body && !notes.HasMore, "Stable release history, numeric order and duplicate tags");
        Expect(NotesPage.From(Enumerable.Repeat(recent, NotesPage.PageSize).ToArray(), null).HasMore, "Release pagination follows unfiltered GitHub page size");
        var formatted = NoteFormatter.Lines(recent.Body).ToArray();
        Expect(formatted[0].Heading && formatted[1].Bullet && formatted[2].Nested, "Notes preserve headings and nested lists");
        Expect(NoteFormatter.Preview(recent.Body, 1) == "Fixed Paint #23" && formatted[2].Text == "Added colors & layers", "Preview uses the first change and keeps issue numbers");
        Expect(NoteFormatter.Preview(null, 1) == "" && !NoteFormatter.Lines(" \n\t").Any(), "Missing release body");
        Expect(NoteFormatter.Preview("- ![demo](https://example.org/a.png) <img src='unsafe'>", 1) == "demo", "Markdown images and HTML stay inert");
        Expect(NoteFormatter.Preview("file_name_2 and https://github.com/aseprite/aseprite/pull/42", 1) == "file_name_2 and #42", "Readable references and identifiers");
        Store.Write(NotesPage.PathFor(1), notes);
        Expect(NotesPage.Read(1)?.Items[0].Text == recent.Body && NotesPage.Read(1)?.ETag == notes.ETag, "Offline release cache and ETag");
        Store.Write(NotesPage.PathFor(1), new NotesPage([new("../main", null, "unsafe")], false, null));
        Expect(NotesPage.Read(1) == null, "Unsafe tags never reach release links");
        File.WriteAllText(NotesPage.PathFor(1), "{");
        Expect(NotesPage.Read(1) == null, "Damaged notes cache ignored");
        Reject<ArgumentOutOfRangeException>(() => NotesPage.Read(0), "Notes page range");
        Expect(ParallelProbes.Workers(1) == 0 && ParallelProbes.Workers(2) == 1 && ParallelProbes.Workers(12) == 2, "Probe workers respect job limits");
        Expect(ParallelProbes.Checks(["CHECK_FUNCTION_EXISTS_GLIBC(mkdir HAVE_MKDIR)", "CHECK_FUNCTION_EXISTS(fseeko HAVE_FSEEKO)",
            "CHECK_FUNCTION_EXISTS(fseeko HAVE_FSEEKO) other()", "include(file)", " CHECK_FUNCTION_EXISTS(n HAVE_N)"]).Length == 2, "Only independent C function calls in reviewed scripts");
        Expect(ParallelProbes.Prepare(Paths.Root, 6, log) == null, "Unknown libarchive uses standard CMake checks");
        Expect(JsonSerializer.Deserialize<Settings>("{}")!.OptimizeCMake, "Existing profiles enable CMake optimization by default");
        foreach (var tag in new[] { "main", "v1.4-alpha", "v1.4-beta3", "1.4.0-rc.1", "v1.3.1-dev", "1.2.3.4.5", "v1.0/../file" })
            Expect(!R(tag).Stable, "Rejected tag " + tag);
        foreach (var relative in new[] { "../bad", "nested/../../bad", "C:/foreign", "file:stream", "CON", "dir/LPT1.txt", "dir/foo. ", "/rooted", @"\\srv\dir", @".\data", @"dir\\item" })
            Reject<InvalidDataException>(() => Paths.Safe(Paths.Root, relative), "Path validation " + relative);
        Expect(Paths.Destination(Paths.DefaultInstall) == Paths.DefaultInstall, "Drive root and default path");
        Expect(Paths.Safe(Paths.Root, "équipe de test/sprite.png").StartsWith(Paths.Root), "Spaces and accents");
        Expect(!Paths.Below(Paths.DefaultInstall, Paths.DefaultInstall + "x"), "Prefix collision");
        Reject<ForgeException>(() => Paths.Destination(Paths.Build), "Build destination protected");
        Reject<ForgeException>(() => Paths.Destination(@"C:\"), "Drive root denied");
        Reject<ForgeException>(() => GitHubReleaseService.ValidateInstructions("other", "m151-bad"), "Unreviewed Skia rejected");
        foreach (var url in new[] { "http://github.com/x", "https://github.com.example.com", "https://github.com:9090", "https://github.com@other.org" })
            Expect(!GitHubReleaseService.Trusted(new Uri(url)), "Origin validation " + url);
        Expect(GitHubReleaseService.Trusted(new Uri("https://release-assets.githubusercontent.com/file")), "Release asset host");
        var noVs = new ToolSet(null, null, null, false);
        log.Info(noVs.ToString());
        Expect(noVs.NeedsVisualStudio && noVs.Script == null, "Tool detection can log a PC without Visual Studio");
        var sdkOnly = noVs with { Sdk = true };
        Expect(sdkOnly.NeedsVisualStudio && sdkOnly.Script == null, "Windows SDK alone still requires Visual Studio");
        var vs = noVs with { VisualStudio = @"C:\Program Files\Microsoft Visual Studio\2022\Community" };
        Expect(vs.NeedsVisualStudio && vs.Script == @"C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\Tools\VsDevCmd.bat"
            && !(vs with { Sdk = true }).NeedsVisualStudio, "Detected Visual Studio keeps its script path and requires the SDK");
        Expect(BuildService.Tasks("[25/100] Building foo") == (25, 100) && BuildService.Tasks("[50/1] bogus") == null, "Ninja status parser");
        Expect(new ProgressInfo(5, .5).Percent == 61 && new ProgressInfo(9).Percent == 100, "Weighted progress");
        Expect(Parallelism.Jobs(new() { Jobs = int.MaxValue }) <= Environment.ProcessorCount && Parallelism.Jobs(new() { Profile = "Eco" }) >= 1, "Job limits");
        string MakeZip(string name, bool symbolic = false)
        {
            var file = Path.Combine(Paths.Root, Guid.NewGuid() + ".zip");
            using var archive = ZipFile.Open(file, ZipArchiveMode.Create);
            var entry = archive.CreateEntry(name);
            if (symbolic) entry.ExternalAttributes = unchecked((int)0xa0000000);
            using var output = new StreamWriter(entry.Open()); output.Write("pixels"); return file;
        }
        string work = Paths.Scratch(Paths.Temp);
        Reject<InvalidDataException>(() => Archives.Extract(MakeZip("../escape"), Path.Combine(work, "broken"), default), "ZIP traversal");
        Reject<InvalidDataException>(() => Archives.Extract(MakeZip("link", true), Path.Combine(work, "sym"), default), "ZIP symbolic link");
        var zip = MakeZip("data/palette.txt"); string dst = Path.Combine(work, "output");
        Archives.Extract(zip, dst, default);
        Expect(File.ReadAllText(Path.Combine(dst, "data", "palette.txt")) == "pixels", "Valid ZIP");
        Reject<IOException>(() => Archives.Extract(zip, dst, default), "Non-empty extraction blocked");
        Reject<OperationCanceledException>(() => Archives.Extract(zip, Path.Combine(work, "cancel"), new(true)), "Extraction cancellation");
        var asset = new Asset("approved.zip", new FileInfo(zip).Length, "https://github.com/", "sha256:" + Paths.Hash(zip));
        Expect(DownloadService.Valid(zip, asset), "Verified cache");
        File.WriteAllText(zip, "corrupt");
        Expect(!DownloadService.Valid(zip, asset), "Corrupt cache excluded");
        Reject<InvalidDataException>(() => Archives.Extract(zip, Path.Combine(work, "invalid"), default), "Corrupt ZIP");
        Reject<InvalidOperationException>(() => Paths.RemoveWork(Paths.Root), "Unmanaged folder protected");
        Paths.RemoveWork(work); Expect(!Directory.Exists(work), "Private cleanup");
        Store.Write(Paths.Config, new Settings { Jobs = 2, Profile = "Eco", KeepBuild = true, Animations = false, OptimizeCMake = false });
        var options = Store.LoadSettings(log);
        Expect(!options.OptimizeCMake, "Standard CMake mode persists");
        Expect(options.Jobs == Math.Min(2, Environment.ProcessorCount) && options.KeepBuild && !options.Animations && options.Profile == "Eco", "Settings persistence");
        File.WriteAllText(Paths.Config, """{"Profile":"Performance","Animations":false,"KeepBuild":true}""");
        var previousSettings = Store.LoadSettings(log);
        Expect(previousSettings.Language == null && previousSettings.Profile == "Performance" && previousSettings.KeepBuild && !previousSettings.Animations, "Upgrade keeps choices, asks for a language once");
        previousSettings.Language = "fr";
        Store.Write(Paths.Config, previousSettings);
        Expect(Store.LoadSettings(log).Language == "fr", "French preference persists");
        previousSettings.Language = "unknown";
        Store.Write(Paths.Config, previousSettings);
        Expect(Store.LoadSettings(log) is { Language: null, Profile: "Performance" }, "Unsupported language leaves other settings intact");
        Localization.Select(null);
        Expect(Localization.Current.Language == "en" && Localization.Tr("Install") == "Install Aseprite", "Default English on any system");
        var resources = Localization.Resources;
        var en = resources.GetResourceSet(System.Globalization.CultureInfo.InvariantCulture, true, false)!;
        var fr = resources.GetResourceSet(System.Globalization.CultureInfo.GetCultureInfo("fr"), true, false)!;
        var englishKeys = en.Cast<System.Collections.DictionaryEntry>().Select(x => (string)x.Key).ToHashSet();
        Expect(englishKeys.Count > 0 && englishKeys.SetEquals(fr.Cast<System.Collections.DictionaryEntry>().Select(x => (string)x.Key)), "Matching English and French catalogs");
        foreach (var resourceName in englishKeys)
        {
            string a = en.GetString(resourceName)!, b = fr.GetString(resourceName)!;
            if (string.IsNullOrWhiteSpace(b) || System.Text.CompositeFormat.Parse(a).MinimumArgumentCount != System.Text.CompositeFormat.Parse(b).MinimumArgumentCount)
                throw new InvalidOperationException("Bad translation or placeholders for " + resourceName);
        }
        Expect(true, $"All {englishKeys.Count} localized formats are valid");
        Localization.Select("fr");
        Expect(ProgressInfo.StageName(4) == "Configuration de CMake" && ProgressInfo.StageName(9) == "Finalisation", "Localized stages, including completion");
        Expect(Localization.UiSize(1536) == "1,5 Kio" && Format.Size(1536) == "1.5 KiB", "Localized byte counts, unchanged diagnostic format");
        Expect(ForgeException.Unsupported("test").Advice.Contains("Cherchez") && new RestartRequired().Message.Contains("redémarrer"), "Translated build error and restart advice");
        Localization.Select("en");
        Expect(ProgressInfo.StageName(4) == "Configuring CMake" && Localization.Tr("Launch") == "Launch Aseprite", "Live switch back to English");
        File.WriteAllText(Paths.Config, "{incomplete");
        Expect(Store.LoadSettings(log).Profile == "Balanced" && Directory.EnumerateFiles(Paths.Root, "*.invalid").Any(), "Corrupt settings archived");
        string steam = Path.Combine(Paths.Root, "steam"); Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), "\"path\" \"D:\\\\Steam Library\"");
        Expect(InstallationDetection.SteamLibraries(steam).Last() == @"D:\Steam Library", "Local Steam library parsing");
        var install = Paths.DefaultInstall; Directory.CreateDirectory(install);
        string id = Guid.NewGuid().ToString("N"); File.WriteAllText(Path.Combine(install, ".spriteforge-id"), id);
        string exe = Path.Combine(install, "aseprite.exe"); File.WriteAllText(exe, "old file");
        var entry = new FileEntry("aseprite.exe", Paths.Hash(exe), new FileInfo(exe).Length);
        var old = new Installation(install, "1.0", "v1.0", true, DateTimeOffset.UtcNow, [], [entry], id);
        Reject<ForgeException>(() => InstallationService.RequireOwner(old with { Managed = false }), "External installation guard");
        Reject<ForgeException>(() => InstallationService.RequireOwner(old with { Id = Guid.NewGuid().ToString("N") }), "Owner marker mismatch");
        string backup = Paths.Scratch(Paths.Backups);
        var snap = new Snapshot(backup, old);
        Directory.CreateDirectory(snap.Bin); File.Copy(exe, Path.Combine(snap.Bin, "aseprite.exe"));
        File.WriteAllText(exe, "unverified replacement");
        var next = old with { Version = "1.1", Tag = "v1.1", Files = [new("aseprite.exe", Paths.Hash(exe), new FileInfo(exe).Length)] };
        Store.Write(Paths.Journal, new Transaction(old, next, snap));
        Store.Write(Paths.Manifest, next);
        string personal = Path.Combine(install, "mine.aseprite"); File.WriteAllText(personal, "project");
        service.Recover();
        Expect(InstallationService.Matches(install, entry) && Store.Read<Installation>(Paths.Manifest)!.Version == "1.0", "Crash recovery restores original bytes and record");
        Expect(File.ReadAllText(personal) == "project" && !File.Exists(Paths.Journal), "Crash recovery keeps untracked files");
        File.WriteAllText(exe, "locally modified");
        service.Uninstall(old);
        Expect(File.ReadAllText(exe) == "locally modified" && File.Exists(personal), "Uninstall skips modified and personal files");
        var run = new EmberRun(new Random(5));
        run.Act();
        for (int i = 0; i < 13; i++) run.Advance(1.0 / 30);
        Expect(run.Lift > 33 && run.Airborne, "Jump reaches its apex");
        run.Act();
        for (int i = 0; i < 15; i++) run.Advance(1.0 / 30);
        Expect(!run.Airborne && run.Lift == 0, "No double jump");
        run.Pause();
        var beforePause = run.Distance;
        run.Advance(4);
        Expect(run.State == RunState.Paused && run.Distance == beforePause, "Paused world does not move");
        run.Act();
        run.Advance(10);
        Expect(run.Distance - beforePause < 10, "A delayed UI tick cannot skip crystals");
        for (int i = 0; i < 120; i++) run.Advance(1.0 / 30);
        Expect(run.State == RunState.Over, "Missed crystal ends only the game");
        run.Act();
        Expect(run.State == RunState.Running && run.Score == 0 && run.Distance == 0, "One input restarts a round");
        for (int i = 0; i < 30 * 600; i++)
        {
            var upcoming = run.Course.First(c => c.X >= EmberRun.PlayerX);
            if (!run.Airborne && (upcoming.X - EmberRun.PlayerX) / run.Speed <= EmberRun.JumpSeconds / 2)
                run.Act();
            run.Advance(1.0 / 30);
            if (run.State == RunState.Over || run.Course.Count > 6) throw new Exception("Invalid course at " + run.Seconds);
        }
        Expect(run.Score > 5000 && run.Score == run.Best, "Ten simulated minutes at rising speed, with stars collected");
        int best = run.Best;
        for (int i = 0; i < 120; i++) run.Advance(1.0 / 30);
        run.Act();
        Expect(run.Best >= best && run.Score == 0, "Best score survives a retry");
        ArcadeChecks.Run(Expect);
        var publisher = LauncherUpdateService.Repository;
        var futureTag = "v99.1.0";
        Asset UpdateAsset(string name) => new(name, 384, $"https://github.com/{publisher}/releases/download/{futureTag}/{name}", null);
        var future = R(futureTag) with { Assets = [UpdateAsset("SpriteForge.exe"), UpdateAsset("SpriteForge.exe.sig")] };
        Expect(JsonSerializer.Deserialize<Settings>("{}") is { CheckLauncherUpdates: true, InstallLauncherUpdates: false },
            "Existing users choose whether to enable automatic restarts");
        Expect(new Settings().CheckLauncherUpdates && LauncherUpdateService.IsNewer(future) && LauncherUpdateService.HasPackage(future),
            "Auto-check defaults on and accepts official release metadata");
        Expect(!LauncherUpdateService.IsNewer(future with { Prerelease = true }) && !LauncherUpdateService.IsNewer(future with { Draft = true })
            && !LauncherUpdateService.IsNewer(R("v" + LauncherUpdateService.Version)) && !LauncherUpdateService.IsNewer(R("v1.0.0"))
            && !LauncherUpdateService.IsNewer(R("v99.1.0.1")), "Previews, drafts, current versions, downgrades and noncanonical launcher tags ignored");
        Expect(!LauncherUpdateService.HasPackage(future with { Assets = [future.Assets[0]] }), "Unsigned release never offered as an automatic update");
        Expect(!LauncherUpdateService.HasPackage(future with { Assets = [future.Assets[0], future.Assets[1] with { Size = 8193 }] }),
            "Oversize detached signature rejected");
        Expect(!LauncherUpdateService.HasPackage(future with { Assets = [future.Assets[0] with { Url = "https://example.org/SpriteForge.exe" }, future.Assets[1]] }),
            "Foreign update source rejected");
        Expect(!LauncherUpdateService.HasPackage(future with { Assets = [future.Assets[0], future.Assets[1], future.Assets[1]] }),
            "Ambiguous update assets rejected");
        using var rsa = RSA.Create(3072);
        var signature = rsa.SignData(Encoding.UTF8.GetBytes("v1.0\n" + Paths.Hash(zip)), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var key = rsa.ExportSubjectPublicKeyInfoPem();
        Expect(LauncherUpdateService.Verify(zip, "v1.0", signature, key), "Authentic update signature");
        Expect(!LauncherUpdateService.Verify(zip, "v1.1", signature, key), "Signature binds release tag");
        string previousLauncher = Path.Combine(Paths.Root, "Previous.bin");
        File.WriteAllText(previousLauncher, "previous");
        bool sawNew = false;
        bool applied = LauncherUpdateService.ReplaceVerified(zip, previousLauncher, "v1.0", signature, key, () =>
        {
            sawNew = Paths.Hash(previousLauncher) == Paths.Hash(zip);
            throw new IOException("Simulated startup failure");
        });
        Expect(sawNew && !applied && File.ReadAllText(previousLauncher) == "previous", "Failed startup restores original launcher");
        Reject<InvalidDataException>(() => LauncherUpdateService.ReplaceVerified(zip, previousLauncher, "v1.1", signature, key,
            () => throw new Exception("Untrusted update was started")), "Mismatched tag rejected before replacement");
        Expect(File.ReadAllText(previousLauncher) == "previous" && !Directory.EnumerateFiles(Paths.Root).Any(f => f.StartsWith(previousLauncher + ".", StringComparison.OrdinalIgnoreCase)),
            "Invalid update leaves original and no temporary file");
        Expect(LauncherUpdateService.ReplaceVerified(zip, previousLauncher, "v1.0", signature, key, () => { })
            && Paths.Hash(previousLauncher) == Paths.Hash(zip) && !Directory.EnumerateFiles(Paths.Root).Any(f => f.StartsWith(previousLauncher + ".", StringComparison.OrdinalIgnoreCase)),
            "Successful signed replacement and backup cleanup");
        File.AppendAllText(zip, "changed");
        Expect(!LauncherUpdateService.Verify(zip, "v1.0", signature, key), "Tampered payload rejected");
        using var timeout = new CancellationTokenSource(300);
        try
        {
            await Processes.Run(Environment.ProcessPath!, ["sleep-child"], Paths.Root, timeout.Token, _ => { });
            throw new Exception("Cancellation failed");
        }
        catch (OperationCanceledException) { Expect(true, "Running child process cancelled"); }
        Console.WriteLine($"{count} checks passed.");
        log.Dispose();
        if (Paths.Below(Path.GetTempPath(), Paths.Root) && Path.GetFileName(Paths.Root).StartsWith("SpriteForgeTests-"))
        {
            foreach (var path in Paths.Walk(Paths.Root).ToArray()) { File.Delete(path); Paths.EmptyParents(path, Paths.Root); }
            foreach (var path in Directory.EnumerateDirectories(Paths.Root, "*", SearchOption.AllDirectories).OrderByDescending(x => x.Length)) Directory.Delete(path);
            Directory.Delete(Paths.Root);
        }
    }
}
