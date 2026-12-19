using System.Text.RegularExpressions;

namespace SpriteForge.Core;

public record Snapshot(string Work, Installation Saved)
{
    public string Bin => Path.Combine(Work, "files");
}
record Transaction(Installation? Old, Installation Next, Snapshot? Undo);
public sealed class InstallationService(ForgeLog log, Action<ProgressInfo> show)
{
    const string Marker = ".spriteforge-id";
    static string MarkerAt(string folder) => Path.Combine(folder, Marker);
    static string At(string folder, FileEntry file)
    {
        var path = Paths.Safe(folder, file.Path);
        Paths.CheckLinks(path);
        return path;
    }
    public static void RequireOwner(Installation app)
    {
        if (!app.Managed || !Guid.TryParseExact(app.Id, "N", out _) || !Paths.Same(Paths.Destination(app.Folder), app.Folder)
            || !File.Exists(MarkerAt(app.Folder)) || File.ReadAllText(MarkerAt(app.Folder)) != app.Id
            || !app.Files.Any(f => f.Path.Equals("aseprite.exe", StringComparison.OrdinalIgnoreCase)))
            throw new ForgeException("This copy is not managed by SpriteForge.", "Locate the installation or select an empty directory for a new build.");
        Paths.CheckLinks(MarkerAt(app.Folder));
    }
    public static void EnsureCurrent(Installation? app)
    {
        var saved = Store.Read<Installation>(Paths.Manifest);
        // Keep unavailable drive records until the user actually chooses a fresh install.
        if (app == null && saved != null && !File.Exists(saved.Exe))
        {
            File.Move(Paths.Manifest, Paths.Manifest + "." + Guid.NewGuid().ToString("N") + ".unavailable");
            return;
        }
        if (app != null)
        {
            RequireOwner(app);
            if (saved == null) throw new ForgeException("The installation record is missing.", "Reopen SpriteForge and locate the application.");
        }
        if (saved != null && (app == null || saved.Id != app.Id || !saved.Managed || !Paths.Same(app.Folder, saved.Folder)))
            throw new ForgeException("The installation record has changed.", "Reopen SpriteForge and check the installation location.");
    }
    public static bool Matches(string dir, FileEntry f)
    {
        var path = At(dir, f);
        return File.Exists(path) && new FileInfo(path).Length == f.Size && Paths.Hash(path) == f.Hash;
    }
    public static FileEntry[] Inventory(string bin, CancellationToken ct)
    {
        Paths.CheckLinks(bin);
        return Paths.Walk(bin).Select(p => (file: p, rel: Path.GetRelativePath(bin, p)))
            .Where(x => x.rel.StartsWith(@"data\", StringComparison.OrdinalIgnoreCase) || x.rel.Equals("aseprite.exe", StringComparison.OrdinalIgnoreCase) ||
                x.rel.Equals("EULA.txt", StringComparison.OrdinalIgnoreCase) || x.rel.Equals("icudtl.dat", StringComparison.OrdinalIgnoreCase)
                || x.rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(x => { ct.ThrowIfCancellationRequested(); return new FileEntry(x.rel, Paths.Hash(x.file), new FileInfo(x.file).Length); }).ToArray();
    }
    public static async Task Smoke(string folder, string version, CancellationToken ct)
    {
        string exe = Path.Combine(folder, "aseprite.exe");
        if (InstallationDetection.VersionAt(exe) is not string v || Release.Parse(v) != Release.Parse(version) || !File.Exists(Path.Combine(folder, "icudtl.dat")) ||
            !File.Exists(Path.Combine(folder, @"data\extensions\aseprite-theme\package.json")))
            throw new ForgeException("Aseprite files are missing or do not match the release.", "Repair the installation or rebuild from verified sources.");
        string stdout = await Processes.Capture(exe, ["--version"], ct);
        // Official stable source archives label locally built executables "-dev" in src/ver/CMakeLists.txt.
        if (!Regex.IsMatch(stdout, @"(?i)aseprite\s+v?" + Regex.Escape(version) + @"(?:-dev)?(?:\s|$)"))
            throw new ForgeException("Aseprite did not report the expected version.", "Check the logs and repair the installation.", new IOException(stdout));
    }
    public async Task Verify(Installation app, CancellationToken ct)
    {
        if (app.Managed)
        {
            RequireOwner(app);
            var damaged = Damaged(app, ct);
            if (damaged.Length > 0) throw new ForgeException($"{damaged.Length} managed files need repair.", "Run Repair installation to recover these files.",
                new InvalidDataException(string.Join("\n", damaged.Select(f => f.Path))));
        }
        await Smoke(app.Folder, app.Version, ct);
        log.Success("Verified Aseprite " + app.Version);
    }
    public static FileEntry[] Damaged(Installation app, CancellationToken ct) => app.Files.Where(f => { ct.ThrowIfCancellationRequested(); return !Matches(app.Folder, f); }).ToArray();

    static void CopyChecked(string source, string target, FileEntry f, bool replace)
    {
        string from = At(source, f), to = At(target, f);
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        string part = to + ".sf-" + Guid.NewGuid().ToString("N");
        try
        {
            File.Copy(from, part);
            if (Paths.Hash(part) != f.Hash) throw new InvalidDataException("Copy did not match inventory: " + f.Path);
            File.Move(part, to, replace);
        }
        finally { if (File.Exists(part)) File.Delete(part); }
    }
    static Snapshot Backup(Installation app, CancellationToken ct)
    {
        string work = Paths.Scratch(Paths.Backups);
        var actual = new List<FileEntry>();
        try
        {
            foreach (var f in app.Files)
            {
                ct.ThrowIfCancellationRequested();
                string path = At(app.Folder, f);
                if (!File.Exists(path)) continue;
                var before = new FileEntry(f.Path, Paths.Hash(path), new FileInfo(path).Length);
                CopyChecked(app.Folder, Path.Combine(work, "files"), before, false);
                actual.Add(before);
            }
            var prefs = Environment.GetEnvironmentVariable("ASEPRITE_USER_FOLDER") ??
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Aseprite");
            foreach (string name in new[] { "aseprite.ini", "user.aseprite-keys", "aseprite.json" })
            {
                var file = Path.Combine(prefs, name);
                if (!File.Exists(file)) continue;
                Paths.CheckLinks(file);
                Directory.CreateDirectory(Path.Combine(work, "preferences"));
                File.Copy(file, Path.Combine(work, "preferences", name));
            }
            return new(work, app with { Files = actual.ToArray() });
        }
        catch { Paths.RemoveWork(work); throw; }
    }
    public static Snapshot? Previous(Installation? app)
    {
        if (app?.Managed != true) return null;
        var snapshot = Store.Read<Snapshot>(Paths.Previous);
        if (snapshot == null || snapshot.Saved.Id != app.Id || !Paths.IsScratch(snapshot.Work) || !Paths.Same(Path.GetDirectoryName(snapshot.Work)!, Paths.Backups)) return null;
        return snapshot;
    }
    public static void ClearBackup(Installation app)
    {
        RequireOwner(app);
        if (Previous(app) is { } backup) { Paths.RemoveWork(backup.Work); File.Delete(Paths.Previous); }
    }

    // Only the recorded managed files participate in the transaction. Extra user files stay in place.
    public async Task<Installation> Install(string bin, string dest, string tag, string[] deps, Installation? old, CancellationToken ct)
    {
        show(new(6));
        string version = tag.TrimStart('v', 'V');
        await Smoke(bin, version, ct);
        var entries = Inventory(bin, ct);
        var app = new Installation(Paths.Destination(dest), version, tag, true, DateTimeOffset.UtcNow, deps, entries, old?.Id ?? Guid.NewGuid().ToString("N"));
        await Apply(old, app, bin, ct);
        return app;
    }
    internal async Task Apply(Installation? old, Installation next, string bin, CancellationToken ct)
    {
        EnsureCurrent(old);
        Processes.CheckClosed();
        var dest = Paths.Destination(next.Folder);
        if (old != null && (!Paths.Same(dest, old.Folder) || old.Id != next.Id)) throw new InvalidOperationException("Ownership changed.");
        Paths.Writable(dest);
        if (old == null && Directory.EnumerateFileSystemEntries(dest).Any())
            throw new ForgeException("The target directory is not empty.", "Choose a dedicated empty folder.");
        var known = (old?.Files ?? []).ToDictionary(f => f.Path, StringComparer.OrdinalIgnoreCase);
        var desired = next.Files.ToDictionary(f => f.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var f in next.Files)
        {
            ct.ThrowIfCancellationRequested();
            if (!Matches(bin, f)) throw new InvalidDataException("Invalid build file: " + f.Path);
            if (!known.ContainsKey(f.Path) && File.Exists(At(dest, f))) throw new ForgeException("A personal file is in the way.", "Move this file outside the installation and retry: " + f.Path);
        }
        show(new(7, 0, "Preparing a recovery copy"));
        Snapshot? undo = old == null ? null : Backup(old, ct);
        var original = undo?.Saved.Files.ToDictionary(f => f.Path, StringComparer.OrdinalIgnoreCase) ?? new();
        bool intact = old != null && old.Files.All(f => original.GetValueOrDefault(f.Path) == f);
        var transaction = new Transaction(old, next, undo);
        Store.Write(Paths.Journal, transaction);
        try
        {
            Processes.CheckClosed();
            if (old == null)
            {
                using var sentinel = new StreamWriter(new FileStream(MarkerAt(dest), FileMode.CreateNew, FileAccess.Write, FileShare.None));
                sentinel.Write(next.Id);
            }
            int i = 0;
            foreach (var f in next.Files.OrderBy(f => f.Path.Equals("aseprite.exe", StringComparison.OrdinalIgnoreCase)))
            {
                ct.ThrowIfCancellationRequested();
                if (original.TryGetValue(f.Path, out var current))
                {
                    if (!Matches(dest, current)) throw new IOException("File changed during installation: " + f.Path);
                    if (current != known[f.Path] && current != f)
                    {
                        string preserved = At(dest, current) + ".user-" + Guid.NewGuid().ToString("N");
                        File.Copy(At(dest, current), preserved);
                        log.Warn("Kept modified file as " + preserved);
                    }
                }
                if (current != f) CopyChecked(bin, dest, f, current != null);
                show(new(7, (double)++i / next.Files.Length, $"{i} / {next.Files.Length} files"));
            }
            foreach (var f in known.Values.Where(f => !desired.ContainsKey(f.Path) && Matches(dest, f))) File.Delete(At(dest, f));
            show(new(8));
            await Verify(next, ct);
            ct.ThrowIfCancellationRequested();
            Store.Write(Paths.Manifest, next);
            File.Delete(Paths.Journal);
        }
        catch { Recover(); throw; }
        if (undo != null)
        {
            try
            {
                if (intact && old!.Tag != next.Tag)
                {
                    var previous = Previous(old);
                    Store.Write(Paths.Previous, undo);
                    if (previous != null) Paths.RemoveWork(previous.Work);
                }
                else Paths.RemoveWork(undo.Work);
            }
            catch (Exception e) { log.Warn("Backup cleanup: " + e.Message); }
        }
        show(new(9));
    }
    public void Recover()
    {
        var t = Store.Read<Transaction>(Paths.Journal);
        if (t == null) return;
        Processes.CheckClosed();
        var dest = Paths.Destination(t.Next.Folder);
        if (t.Old == null && !File.Exists(MarkerAt(dest))) { File.Delete(Paths.Journal); return; }
        RequireOwner(t.Next);
        log.Warn("Restoring interrupted installation.");
        var prior = t.Undo?.Saved.Files.ToDictionary(f => f.Path, StringComparer.OrdinalIgnoreCase) ?? new();
        if (t.Old != null)
        {
            if (t.Old.Id != t.Next.Id || !Paths.Same(t.Old.Folder, dest) || t.Undo == null || !Paths.IsScratch(t.Undo.Work)) throw new InvalidDataException("Invalid recovery record.");
            foreach (var f in prior.Values)
            {
                if (Matches(dest, f)) continue;
                var after = t.Next.Files.FirstOrDefault(x => x.Path.Equals(f.Path, StringComparison.OrdinalIgnoreCase));
                if (File.Exists(At(dest, f)) && (after == null || !Matches(dest, after))) throw new IOException("File changed outside SpriteForge: " + f.Path);
                CopyChecked(t.Undo.Bin, dest, f, true);
            }
            Store.Write(Paths.Manifest, t.Old);
        }
        foreach (var f in t.Next.Files.Where(f => !prior.ContainsKey(f.Path) && Matches(dest, f)))
        {
            string file = At(dest, f);
            File.Delete(file); Paths.EmptyParents(file, dest);
        }
        if (t.Old == null) { File.Delete(Paths.Manifest); File.Delete(MarkerAt(dest)); }
        File.Delete(Paths.Journal);
        if (t.Undo != null) Paths.RemoveWork(t.Undo.Work);
        log.Success("Recovery complete.");
    }
    public async Task<Installation> Rollback(Installation app, CancellationToken ct)
    {
        RequireOwner(app);
        var snap = Previous(app) ?? throw new IOException("No backup.");
        if (snap.Saved.Files.Any(f => !Matches(snap.Bin, f)))
            throw new ForgeException("The backup failed verification.", "Keep your current installation or repair it from source.");
        await Smoke(snap.Bin, snap.Saved.Version, ct);
        var target = snap.Saved with { Folder = app.Folder };
        await Apply(app, target, snap.Bin, ct);
        return target;
    }
    public async Task<bool> RepairFromCache(Installation app, CancellationToken ct)
    {
        RequireOwner(app);
        var damaged = Damaged(app, ct);
        log.Info($"Found {damaged.Length} damaged or missing files.");
        if (damaged.Length == 0) { await Verify(app, ct); return true; }
        if (!Directory.Exists(Paths.Build)) return false;
        foreach (var dir in Directory.EnumerateDirectories(Paths.Build, "sf-*").Where(Paths.IsScratch))
        {
            string bin = Path.Combine(dir, "out", "bin");
            if (!app.Files.All(f => Matches(bin, f))) continue;
            await Apply(app, app, bin, ct);
            return true;
        }
        return false;
    }
    public static long Reclaimable(Installation app)
    {
        RequireOwner(app);
        return app.Files.Where(f => Matches(app.Folder, f)).Sum(f => f.Size);
    }
    public async Task<Installation> Move(Installation app, string destination, CancellationToken ct)
    {
        EnsureCurrent(app); Processes.CheckClosed();
        await Verify(app, ct);
        string target = Paths.Destination(destination);
        Paths.Writable(target);
        if (Paths.Below(app.Folder, target) || Directory.EnumerateFileSystemEntries(target).Any())
            throw new ForgeException("The selected directory cannot be used.", "Choose an empty directory outside the current installation.");
        var moved = app with { Folder = target };
        var copied = new List<FileEntry>();
        try
        {
            foreach (var file in app.Files)
            {
                ct.ThrowIfCancellationRequested();
                CopyChecked(app.Folder, target, file, false); copied.Add(file);
            }
            using (var marker = new StreamWriter(new FileStream(MarkerAt(target), FileMode.CreateNew))) marker.Write(app.Id);
            await Verify(moved, ct);
            Processes.CheckClosed();
            Store.Write(Paths.Manifest, moved);
        }
        catch
        {
            foreach (var f in copied.Where(f => Matches(target, f))) { string file = At(target, f); File.Delete(file); Paths.EmptyParents(file, target); }
            if (File.Exists(MarkerAt(target)) && File.ReadAllText(MarkerAt(target)) == app.Id) File.Delete(MarkerAt(target));
            throw;
        }
        try
        {
            foreach (var f in app.Files.Where(f => Matches(app.Folder, f))) { string file = At(app.Folder, f); File.Delete(file); Paths.EmptyParents(file, app.Folder); }
            File.Delete(MarkerAt(app.Folder));
        }
        catch (IOException e) { log.Warn("Some original files were left in place. " + e.Message); }
        return moved;
    }
    public void Uninstall(Installation app)
    {
        EnsureCurrent(app);
        Processes.CheckClosed();
        foreach (var f in app.Files.OrderByDescending(f => f.Path.Equals("aseprite.exe", StringComparison.OrdinalIgnoreCase)))
        {
            var path = At(app.Folder, f);
            if (Matches(app.Folder, f)) { File.Delete(path); Paths.EmptyParents(path, app.Folder); }
            else if (File.Exists(path)) log.Warn("Kept modified file: " + path);
        }
        ClearBackup(app);
        File.Delete(MarkerAt(app.Folder));
        File.Delete(Paths.Manifest);
        if (!Directory.EnumerateFileSystemEntries(app.Folder).Any()) Directory.Delete(app.Folder);
        log.Success("Removed managed files. Personal files were kept.");
    }
}
