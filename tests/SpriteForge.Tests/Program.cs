using SpriteForge.Core;
using System.Diagnostics;

Paths.Root = Path.Combine(Path.GetTempPath(), "SpriteForgeTests-" + Guid.NewGuid().ToString("N"));
if (args is ["configure" or "configure-standard", string tree])
{
    var work = Path.GetFullPath(tree);
    Paths.Root = Path.Combine(work, "ConfigTest");
    using var log = new ForgeLog();
    log.Line += line => { if (line.Level != "INFO" || line.Text.Contains("parallel")) Console.WriteLine(line); };
    var tools = await ToolDetection.Detect(default);
    await new BuildService(log, _ => { }, args[0] == "configure").Configure(work, tools, Parallelism.Jobs(new()), default);
    return;
}
if (args is ["resume-test", string trial])
{
    Paths.Root = Path.GetFullPath(trial);
    if (!Path.GetFileName(Paths.Root).StartsWith("Run-") || File.Exists(Paths.Manifest))
        throw new InvalidOperationException("Expected an interrupted, uninstalled test build.");
    var work = Paths.WorkFolders(Paths.Build).Single();
    var source = Path.Combine(work, "src");
    var release = new GitHubReleaseService().CachedRelease() ?? throw new InvalidDataException("No recorded release.");
    var asset = release.Get($"Aseprite-{release.Tag}-Source.zip", "aseprite/aseprite");
    if (!DownloadService.Valid(Path.Combine(Paths.DefaultCache, DownloadService.Key(asset)), asset))
        throw new InvalidDataException("Cached source failed verification.");
    GitHubReleaseService.ValidateInstructions(File.ReadAllText(Path.Combine(source, "INSTALL.md")),
        File.ReadAllText(Path.Combine(source, "laf", "misc", "skia-tag.txt")).Trim());
    using var log = new ForgeLog();
    var tools = await ToolDetection.Detect(default, true);
    if (tools.NeedsVisualStudio || tools.CMake == null || tools.Ninja == null)
        throw new InvalidOperationException("Existing test toolchain not found.");
    Console.WriteLine($"Resuming {release.Tag} with {tools.CMake}");
    var output = await new BuildService(log, _ => { }).Compile(work, tools, Parallelism.Jobs(new()), default);
    File.Copy(Path.Combine(source, "EULA.txt"), Path.Combine(output, "EULA.txt"), true);
    var service = new InstallationService(log, _ => { });
    var app = await service.Install(output, Paths.DefaultInstall, release.Tag, ["MSVC x64", "m124-08a5439a6b"], null, default);
    await service.Verify(app, default);
    Console.WriteLine($"PASS  {app.Tag}, {app.Files.Length} files, {app.Size} bytes");
    service.Uninstall(app);
    Paths.RemoveWork(work);
    Console.WriteLine("PASS  Work directory cleanup");
    return;
}
if (args is ["install-stable", string root])
{
    Paths.Root = Path.Combine(Path.GetFullPath(root), "Run-" + Guid.NewGuid().ToString("N")[..8]);
    var config = new Settings { PortableCMake = true };
    using var log = new ForgeLog();
    int step = -1;
    void Progress(ProgressInfo info)
    {
        if (step != info.Stage)
            Console.WriteLine($"{DateTime.Now:T} Stage {step = info.Stage} {info.Detail}");
    }
    var dependencies = new DependencyService(new GitHubReleaseService(), log, Progress);
    var plan = await dependencies.Check(config, null, null, default);
    Console.WriteLine(plan.Summary(config.Install));
    if (plan.Tools.NeedsVisualStudio) throw new InvalidOperationException("Integration tests never install shared tools.");
    var work = Paths.Scratch(Paths.Build);
    var output = await dependencies.Build(plan, config, work, default);
    var service = new InstallationService(log, Progress);
    var app = await service.Install(output, config.Install, plan.Recipe.Release.Tag, [plan.Recipe.SkiaTag], null, default);
    await service.Verify(app, default);
    Console.WriteLine($"PASS  {app.Tag}, {app.Files.Length} files, {app.Size} bytes");
    service.Uninstall(app);
    Paths.RemoveWork(work);
    Console.WriteLine("PASS  Work directory cleanup");
    return;
}
if (args is ["sleep-child"]) { await Task.Delay(15000); return; }
if (args is ["signature"])
{
    using var log = new ForgeLog();
    var temp = Paths.Scratch(Paths.Temp);
    try
    {
        var file = Path.Combine(temp, "vs_BuildTools.exe");
        await new DownloadService(log, _ => { }).Download(new("VS", 0, "https://aka.ms/vs/17/release/vs_BuildTools.exe", null), file, 1, default);
        Authenticode.VerifyMicrosoft(file);
        Console.WriteLine("PASS  Microsoft signature verified, installer not executed.");
    }
    finally { Paths.RemoveWork(temp); }
    return;
}
if (args.Length == 0)
{
    await Checks.Run();
    return;
}
if (args.FirstOrDefault() == "versions")
{
    Paths.Root = Path.Combine(Path.GetFullPath(args[1]), "RealVersions-" + Guid.NewGuid().ToString("N"));
    using var log = new ForgeLog();
    log.Line += Console.WriteLine;
    var installs = new InstallationService(log, _ => { });
    var first = await installs.Install(Path.GetFullPath(args[2]), Paths.DefaultInstall, "v1.3.18.6", ["MSVC", "Skia"], null, default);
    var project = Path.Combine(first.Folder, "preserve-me.aseprite");
    File.WriteAllText(project, "test");
    // Break the final check after real file replacement and verify the preimage was fully restored.
    bool injected = false;
    var fault = new InstallationService(log, info =>
    {
        if (info.Stage != 8) return;
        injected = true;
        throw new IOException("Injected post-copy failure");
    });
    try { await fault.Install(Path.GetFullPath(args[3]), first.Folder, "v1.3.18.7", ["MSVC", "Skia"], first, default); }
    catch (IOException e) when (e.Message == "Injected post-copy failure") { }
    if (!injected || Store.Read<Installation>(Paths.Manifest)?.Tag != first.Tag)
        throw new Exception("Recovery did not restore the manifest");
    await installs.Verify(first, default);
    Console.WriteLine("PASS  Post-copy failure restored previous version and file hashes");
    var next = await installs.Install(Path.GetFullPath(args[3]), first.Folder, "v1.3.18.7", ["MSVC", "Skia"], first, default);
    var before = await installs.Rollback(next, default);
    await installs.Verify(before, default);
    if (first.Version != before.Version || File.ReadAllText(project) != "test") throw new Exception("Rollback error");
    var moved = await installs.Move(before, Path.Combine(Paths.Root, "Déplacement réel", "Art"), default);
    await installs.Verify(moved, default);
    if (File.Exists(before.Exe) || !File.Exists(project)) throw new Exception("Move left files");
    Console.WriteLine("PASS  Upgrade -> rollback -> move");
    installs.Uninstall(moved);
    return;
}
if (args.FirstOrDefault() == "bench")
{
    foreach (var exe in args.Skip(1)) await Bench.Run(exe);
    return;
}
if (args.FirstOrDefault() == "upgrade")
{
    Paths.Root = Path.Combine(Path.GetFullPath(args[1]), "E2E");
    if (File.Exists(Paths.Manifest)) throw new IOException("Non-empty test folder.");
    using var log = new ForgeLog();
    var config = new Settings { KeepBuild = true };
    var api = new GitHubReleaseService();
    var dep = new DependencyService(api, log, _ => { });
    var plan = await dep.Check(config, null, "v1.3.18.6", default);
    Console.WriteLine(plan.Summary(config.Install));
    if (plan.Tools.NeedsVisualStudio) throw new IOException("Test requires preinstalled C++ tools.");
    var work = Paths.Scratch(Paths.Build);
    var bin = await dep.Build(plan, config, work, default);
    var install = new InstallationService(log, _ => { });
    var before = await install.Install(bin, config.Install, plan.Recipe.Release.Tag, [plan.Recipe.SkiaTag], null, default);
    var currentBin = Path.Combine(Directory.EnumerateDirectories(Path.Combine(args[1], "Integration", "Build"), "sf-*").First(), "out", "bin");
    var next = await install.Install(currentBin, config.Install, "v1.3.18.7", [plan.Recipe.SkiaTag], before, default);
    var restored = await install.Rollback(next, default);
    await install.Verify(restored, default);
    if (restored.Version != before.Version || next.Version == before.Version) throw new IOException("Rollback failed.");
    Console.WriteLine($"PASS  {before.Version} -> {next.Version} -> {restored.Version}");
    install.Uninstall(restored);
    return;
}
if (args.FirstOrDefault() == "lifecycle")
{
    await Lifecycle.Run(Path.GetFullPath(args[1]));
    return;
}
if (args.FirstOrDefault() == "network")
{
    Paths.Root = Path.Combine(Path.GetFullPath(args[1]), "NetTest");
    using var log = new ForgeLog();
    log.Line += Console.WriteLine;
    var api = new GitHubReleaseService();
    var recipe = await api.Resolve(await api.Latest(default), default);
    Console.WriteLine(recipe.Release.Tag + " / " + recipe.SkiaTag);
    Console.WriteLine((await api.Latest(default)).Tag);
    var downloader = new DownloadService(log, _ => { });
    foreach (var a in new[] { recipe.Source, recipe.Skia, await api.Portable(false, default), await api.Portable(true, default) })
    {
        Console.WriteLine(a);
        await downloader.Fetch(a, Paths.DefaultCache, 2, default);
    }
    return;
}
if (args.FirstOrDefault() == "compile")
{
    var input = Path.GetFullPath(args[1]);
    Paths.Root = Path.Combine(input, "Integration");
    using var log = new ForgeLog();
    var tools = await ToolDetection.Detect(default);
    Console.WriteLine(tools);
    var work = args.Length > 2 ? args[2] : Paths.Scratch(Paths.Build);
    Console.WriteLine(work);
    if (args.Length < 3)
    {
        void Unpack(string zip, string dir, string hash)
        {
            string f = Path.Combine(input, zip);
            if (Paths.Hash(f) != hash) throw new InvalidDataException("Archive digest mismatch");
            Archives.Extract(f, Path.Combine(work, dir), default);
        }
        Unpack("Aseprite-v1.3.18.7-Source.zip", "src", "51942914C0D714A840E9E4C69A88E5455B83C15C32005F811263773FDA620618");
        Unpack("Skia-Windows-Release-x64.zip", "skia", "5A371A4B2819BB4EB96E36CD75FA623585E1D5477E253A970302B6F2471B6934");
    }
    int last = -1;
    var bin = await new BuildService(log, p => { if (last != p.Percent) Console.WriteLine($"{DateTime.Now:T} {last = p.Percent}% {p.Detail}"); })
        .Compile(work, tools, Parallelism.Jobs(new()), default);
    Console.WriteLine(await Processes.Capture(Path.Combine(bin, "aseprite.exe"), ["--version"], default));
    return;
}
