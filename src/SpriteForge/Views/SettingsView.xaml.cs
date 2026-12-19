using SpriteForge.Core;
using SpriteForge.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace SpriteForge.Views;

public partial class SettingsView : UserControl
{
    MainViewModel VM => (MainViewModel)DataContext;
    public Action<string>? Command;
    public int Active { get; private set; }
    public SettingsView()
    {
        InitializeComponent();
        SelfUpdate.IsEnabled = LauncherUpdateService.Enabled;
        UpdateInfo.Text = SelfUpdate.IsEnabled ? "Updates are verified using the publisher's signing key." : "Launcher updates are disabled until an official repository and signing key are configured.";
    }
    public void ShowTab(int n)
    {
        Active = n;
        ((RadioButton)Tabs.Children[n]).IsChecked = true;
        for (int i = 0; i < Pages.Children.Count; i++) Pages.Children[i].Visibility = i == n ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
        if (n == 1) RefreshBuild();
        if (n is 2 or 3) Command?.Invoke("sizes");
    }
    void RefreshBuild()
    {
        foreach (RadioButton b in Profiles.Children) b.IsChecked = b.Content.ToString() == VM.Options.Profile;
        Jobs.Text = VM.Options.Jobs == 0 ? Parallelism.Jobs(VM.Options).ToString() : VM.Options.Jobs.ToString();
        ProfileInfo.Text = VM.Options.Profile switch { "Eco" => "Leaves more resources available for other apps.", "Performance" => "Uses available CPU cores when memory allows.", _ => "Balances compile speed with everyday use." };
    }
    public void Sizes(string install, string cache, string build, string backup, bool hasBackup)
    {
        InstalledSize.Text = install; CacheSize.Text = cache; BuildSize.Text = build; BackupSize.Text = backup;
        RemoveBackup.IsEnabled = RollbackButton.IsEnabled = hasBackup;
    }
    void Back(object s, RoutedEventArgs e) => Command?.Invoke("back");
    void OptionClick(object s, RoutedEventArgs e) => Command?.Invoke((string)((Button)s).Tag);
    void SelectTab(object s, RoutedEventArgs e) => ShowTab(Tabs.Children.IndexOf((UIElement)s));
    void Profile(object s, RoutedEventArgs e) { VM.Options.Profile = ((RadioButton)s).Content.ToString()!; SetJobs(0); }
    void SetJobs(int n) { VM.Options.Jobs = Math.Clamp(n, 0, Environment.ProcessorCount); RefreshBuild(); Command?.Invoke("save"); }
    void Less(object s, RoutedEventArgs e) => SetJobs(Math.Max(1, (VM.Options.Jobs == 0 ? Parallelism.Jobs(VM.Options) : VM.Options.Jobs) - 1));
    void More(object s, RoutedEventArgs e) => SetJobs((VM.Options.Jobs == 0 ? Parallelism.Jobs(VM.Options) : VM.Options.Jobs) + 1);
    void Auto(object s, RoutedEventArgs e) => SetJobs(0);
    void Save(object s, RoutedEventArgs e) => Command?.Invoke("save");
}
