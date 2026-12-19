using SpriteForge.Core;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace SpriteForge.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    public Settings Options { get; set; } = new();
    public Installation? Current { get; set; }
    public Release? Latest { get; set; }
    public string Network { get; set; } = "Connecting";
    public bool Ready { get; set; }
    public bool Busy { get; set; }
    public bool Missing { get; set; }
    public bool Locked { get; set; }
    public bool HasApp => Current != null;
    public bool Managed => Current?.Managed == true;
    public bool Editable => Ready && !Locked && !Busy;
    public bool CanChange => Editable && (!HasApp || Managed);
    public bool External => Current is { Managed: false };
    public bool Newer => Latest != null && Current != null && Release.Parse(Latest.Tag) > Release.Parse(Current.Version);
    public bool Offer => Managed && Newer && !Missing && Options.RemindAfter < DateTimeOffset.Now;
    public bool CanLocate => !Managed;
    public string Version => Current?.Version ?? "Not installed";
    public string Folder => Current?.Folder ?? Options.Install;
    public string FolderLabel => External ? "External installation" : "Installation directory";
    public string Status => !Ready ? "Looking for Aseprite" : Missing ? "Installation needs repair" : !HasApp ? "Aseprite not detected" :
        Newer ? "Update available" : External ? "External installation" : Latest == null || Network != "Online" ? "Installed" : "You're up to date";
    public string Description => !Ready ? "Checking local folders and Steam libraries." : Missing ? "Some files are missing. Repair the installation to continue." :
        !HasApp ? "Install Aseprite from source or locate an existing installation." :
        External ? $"Installed version {Version}  ·  Managed outside SpriteForge. Use the original provider for updates." :
        Newer ? $"Installed version   {Version}\nLatest version        {Latest!.Number}" : $"Installed version   {Version}\nBuilt locally from source.";
    public string Primary => Missing ? "Repair Installation" : !HasApp ? "Install Aseprite" : Offer ? "Update Now" : "Launch Aseprite";
    public string Second => Offer ? "Launch Current Version" : "Locate Existing Installation";
    public bool ShowSecond => Offer || !HasApp;
    public string Icon => "/SpriteForge;component/Assets/Icons/" + (HasApp && !Missing && !Offer ? "play.png" : "download.png");
    public string ReleaseTitle => Latest == null ? "Stable release" : $"Aseprite {Latest.Number}";
    public string Preview { get; set; } = "";
    public string ReleaseNote => Newer && Preview.Length > 0 ? Preview :
        Network == "Online" ? "Latest stable release" : Latest != null ? "Last known stable release" : "Check for updates in Settings";
    public Brush StatusColor => Missing ? Brushes.LightCoral : !HasApp || Newer ? Brushes.SandyBrown : Brushes.MediumAquamarine;
    public Brush NetworkColor => Network == "Online" ? Brushes.MediumAquamarine : Network == "Connecting" ? Brushes.LightSlateGray : Brushes.SandyBrown;
    public string Launcher => "SpriteForge " + LauncherUpdateService.Version;
    public string JobsLabel => $"Using up to {Parallelism.Jobs(Options)} of {Environment.ProcessorCount} logical processors, limited by available memory.";
    public event PropertyChangedEventHandler? PropertyChanged;
    public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}
