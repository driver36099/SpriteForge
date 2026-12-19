using SpriteForge.Core;
using System.ComponentModel;
using static SpriteForge.Core.Localization;
using System.Windows.Media;

namespace SpriteForge.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    public Localization Text => Localization.Current;
    public string NetworkLabel => Tr(Network == "GitHub unavailable" ? "GitHubUnavailable" : Network);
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
    public string Version => Current?.Version ?? Tr("NotInstalled");
    public string Folder => Current?.Folder ?? Options.Install;
    public string HelpHint => Tr(External ? "ExternalHint" : Managed ? "VerifyHint" : "LocateHintShort");
    public string FolderLabel => Tr(External ? "External" : "InstallFolder");
    public string Status => Tr(!Ready ? "Looking" : Missing ? "RepairNeeded" : !HasApp ? "NotFound" :
        Newer ? "Available" : External ? "External" : Latest == null || Network != "Online" ? "Installed" : "UpToDate");
    public string Description => !Ready ? Tr("LookingInfo") : Missing ? Tr("MissingInfo") :
        !HasApp ? Tr("InstallInfo") : External ? Tr("ExternalInfo", Version) :
        Newer ? Tr("Versions", Version, Latest!.Number) : Tr("LocalVersion", Version);
    public string Primary => Tr(Missing ? "Repair" : !HasApp ? "Install" : Offer ? "UpdateNow" : "Launch");
    public string Second => Tr(Offer ? "LaunchCurrent" : "LocateExisting");
    public bool ShowSecond => Offer || !HasApp;
    public string Icon => "/SpriteForge;component/Assets/Icons/" + (HasApp && !Missing && !Offer ? "play.png" : "download.png");
    public string ReleaseTitle => Latest == null ? Tr("StableRelease") : $"Aseprite {Latest.Number}";
    public string Preview { get; set; } = "";
    public string ReleaseNote => Newer && Preview.Length > 0 ? Preview :
        Tr(Network == "Online" ? "LatestStable" : Latest != null ? "LastKnown" : "CheckInSettings");
    public Brush StatusColor => Missing ? Brushes.LightCoral : !HasApp || Newer ? Brushes.SandyBrown : Brushes.MediumAquamarine;
    public Brush NetworkColor => Network == "Online" ? Brushes.MediumAquamarine : Network == "Connecting" ? Brushes.LightSlateGray : Brushes.SandyBrown;
    public string Launcher => "SpriteForge " + LauncherUpdateService.Version;
    public string JobsLabel => Tr("JobsLabel", Parallelism.Jobs(Options), Environment.ProcessorCount);
    public event PropertyChangedEventHandler? PropertyChanged;
    public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}
