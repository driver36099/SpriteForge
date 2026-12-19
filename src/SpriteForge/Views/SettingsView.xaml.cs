using SpriteForge.Core;
using SpriteForge.ViewModels;
using System.Windows;
using System.Windows.Controls;
using static SpriteForge.Core.Localization;

namespace SpriteForge.Views;

public partial class SettingsView : UserControl
{
    MainViewModel VM => (MainViewModel)DataContext;
    public Action<string>? Command;
    public Action<string>? LanguageChanged;
    public int Active { get; private set; } = -1;
    bool refreshing;

    public SettingsView()
    {
        InitializeComponent();
        SelfUpdate.Visibility = LauncherUpdateService.Enabled ? Visibility.Visible : Visibility.Collapsed;
        ManualUpdate.Visibility = LauncherUpdateService.Enabled ? Visibility.Collapsed : Visibility.Visible;
    }

    public void ShowTab(int n)
    {
        Active = n;
        ((RadioButton)Tabs.Children[n]).IsChecked = true;
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == n ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
        RefreshLanguage();
        if (n is 2 or 3) Command?.Invoke("sizes");
    }

    public void RefreshLanguage()
    {
        refreshing = true;
        try
        {
            (Core.Localization.Current.Language == "fr" ? French : English).IsChecked = true;
            foreach (RadioButton b in Profiles.Children) b.IsChecked = (string)b.Tag == VM.Options.Profile;
            int jobs = VM.Options.Jobs;
            int count = jobs == 0 ? Parallelism.Jobs(VM.Options) : jobs;
            Jobs.Text = count.ToString();
            FewerJobs.IsEnabled = count > 1;
            MoreJobs.IsEnabled = count < Environment.ProcessorCount;
            AutoJobs.IsEnabled = jobs != 0;
            ProfileInfo.Text = Tr(jobs == 0 ? VM.Options.Profile + "Hint" : "ManualHint");
        }
        finally { refreshing = false; }
    }

    public void Sizes(long? install, long? cache, long? build, long? backup, bool hasBackup)
    {
        static string Display(long? value) => value switch { null => "…", < 0 => Tr("Unavailable"), _ => UiSize(value.Value) };
        InstalledSize.Text = Display(install); CacheSize.Text = Display(cache);
        BuildSize.Text = Display(build); BackupSize.Text = Display(backup);
        ClearCache.IsEnabled = cache > 0;
        ClearBuild.IsEnabled = build > 0;
        RemoveBackup.IsEnabled = hasBackup && backup > 0;
        RollbackButton.Visibility = hasBackup ? Visibility.Visible : Visibility.Collapsed;
    }

    void RevealOptions(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Expander section)
            Dispatcher.InvokeAsync(() => { if (section.IsVisible && section.IsExpanded) section.BringIntoView(); },
                System.Windows.Threading.DispatcherPriority.Loaded);
    }

    void Back(object s, RoutedEventArgs e) => Command?.Invoke("back");
    void OptionClick(object s, RoutedEventArgs e) => Command?.Invoke((string)((Button)s).Tag);
    void SelectTab(object s, RoutedEventArgs e)
    {
        int n = Tabs.Children.IndexOf((UIElement)s);
        if (n != Active) ShowTab(n);
    }
    void SetLanguage(object s, RoutedEventArgs e)
    {
        if (!refreshing) LanguageChanged?.Invoke((string)((RadioButton)s).Tag);
    }
    void Profile(object s, RoutedEventArgs e)
    {
        if (refreshing) return;
        VM.Options.Profile = (string)((RadioButton)s).Tag;
        SetJobs(0);
    }
    void SetJobs(int n)
    {
        VM.Options.Jobs = Math.Clamp(n, 0, Environment.ProcessorCount);
        RefreshLanguage();
        Command?.Invoke("save");
    }
    void Less(object s, RoutedEventArgs e) => SetJobs(Math.Max(1, (VM.Options.Jobs == 0 ? Parallelism.Jobs(VM.Options) : VM.Options.Jobs) - 1));
    void More(object s, RoutedEventArgs e) => SetJobs((VM.Options.Jobs == 0 ? Parallelism.Jobs(VM.Options) : VM.Options.Jobs) + 1);
    void Auto(object s, RoutedEventArgs e) => SetJobs(0);
    void Save(object s, RoutedEventArgs e) => Command?.Invoke("save");
}
