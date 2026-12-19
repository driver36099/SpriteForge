using System.Runtime.InteropServices;

using static SpriteForge.Core.Localization;

namespace SpriteForge.Core;

public static class ShortcutService
{
    static string FileName => Path.Combine(Paths.Root, "shortcuts.json");
    internal static string? TestFolder { get; set; }
    static string PathFor(bool desktop) => Path.Combine(TestFolder == null ? Environment.GetFolderPath(desktop ?
        Environment.SpecialFolder.DesktopDirectory : Environment.SpecialFolder.Programs) : Path.Combine(TestFolder, desktop ? "Desktop" : "Start"), "Aseprite (SpriteForge).lnk");
    public static void Create(Installation app, bool desktop)
    {
        InstallationService.RequireOwner(app);
        var links = Store.Read<Dictionary<string, string>>(FileName) ?? new();
        string path = PathFor(desktop);
        if (File.Exists(path) && links.GetValueOrDefault(path) != Paths.Hash(path))
            throw new ForgeException(Tr("ShortcutTaken"), Tr("ShortcutTakenHelp"));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        try
        {
            dynamic link = shell.CreateShortcut(path);
            try
            {
                link.TargetPath = app.Exe;
                link.WorkingDirectory = app.Folder;
                link.IconLocation = app.Exe + ",0";
                link.Description = "Launch Aseprite";
                link.Save();
            }
            finally { Marshal.FinalReleaseComObject(link); }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
        links[path] = Paths.Hash(path);
        Store.Write(FileName, links);
    }
    public static void Remove(bool recreate = false, Installation? app = null)
    {
        var links = Store.Read<Dictionary<string, string>>(FileName) ?? new();
        foreach (bool desktop in new[] { true, false })
        {
            string path = PathFor(desktop);
            if (!File.Exists(path) || links.GetValueOrDefault(path) != Paths.Hash(path)) continue;
            if (recreate && app != null) Create(app, desktop);
            else File.Delete(path);
        }
        if (!recreate) File.Delete(FileName);
    }
}
