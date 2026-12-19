using SpriteForge.Core;
using static SpriteForge.Core.Localization;
using SpriteForge.Views;
using SpriteForge.ViewModels;
using Microsoft.Win32;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SpriteForge;

public partial class MainWindow : Window
{
    readonly MainViewModel vm = new();
    readonly ForgeLog log = new();
    readonly GitHubReleaseService api = new();
    readonly InstallationService installs;
    SettingsView? loadedSettings;
    SettingsView settingsView
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = new SettingsView { Command = RunOption, LanguageChanged = ChangeLanguage };
                SettingsHost.Content = loadedSettings;
            }
            return loadedSettings;
        }
    }
    readonly CancellationTokenSource lifetime = new();
    readonly Stopwatch stopwatch = new();
    readonly DispatcherTimer pulse = new() { Interval = TimeSpan.FromMilliseconds(225) };
    readonly BitmapImage[] frames = Enumerable.Range(0, 8).Select(i => new BitmapImage(new Uri($"pack://application:,,,/SpriteForge;component/Assets/Sprites/forge{i}.png"))).ToArray();
    readonly TextBlock[] stages = new TextBlock[ProgressInfo.StageCount];
    volatile ProgressInfo last = new(0);
    CancellationTokenSource? operation;
    TaskCompletionSource<string>? prompt;
    TaskCompletionSource<string>? languageChoice;
    bool closeWhenDone, started, logsOpen;
    int tick, previousStep = -1;
    double savedHeight;
    int firstStage;
    readonly ConcurrentQueue<LogLine> pending = new();
    readonly ObservableCollection<DisplayLine> lines = [];
    int queued;
    record DisplayLine(LogLine Entry, Brush Color) { public override string ToString() => Entry.ToString(); }
    readonly Func<CancellationToken, Task<Release>> checkRelease;
    public MainWindow() : this(null) { }
    internal MainWindow(Func<CancellationToken, Task<Release>>? check,
        Func<CancellationToken, Task<Release?>>? launcherCheck = null)
    {
        checkRelease = check ?? (ct => api.Latest(ct));
        // Use a separate client to keep the launcher's releases independent of Aseprite's cache.
        checkLauncher = launcherCheck;
        if (check == null)
            checkLauncher = new LauncherUpdateService(new GitHubReleaseService(), log, _ => { }).Check;
        InitializeComponent();
        DataContext = vm;
        LogView.ItemsSource = lines;
        installs = new(log, Report);
        log.Line += OnLine;
        for (int i = 0; i < stages.Length; i++)
        {
            var label = new TextBlock { FontSize = 14, Height = 27, VerticalAlignment = VerticalAlignment.Center };
            stages[i] = label; StageList.Children.Add(label);
        }
        pulse.Tick += (_, _) => Paint();
        Activated += (_, _) => UpdatePulse();
        Deactivated += (_, _) => { Game?.Suspend(); UpdatePulse(); };
        Closed += (_, _) => { EndGame(); pulse.Stop(); lifetime.Cancel(); log.Line -= OnLine; log.Dispose(); };
        MaxHeight = SystemParameters.WorkArea.Height;
        MinHeight = Math.Min(525, MaxHeight);
        MinWidth = Math.Min(718, SystemParameters.WorkArea.Width);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        if (MaxHeight < Height) Height = MaxHeight;
        SizeChanged += (_, _) => FitContent();
    }
    void FitContent()
    {
        double scale = Math.Min(1, Math.Min(ActualWidth / 718, ActualHeight / (525 + (logsOpen ? LogPanel.Height : 0))));
        if (scale > 0) WindowGrid.LayoutTransform = scale >= 1 ? Transform.Identity : new ScaleTransform(scale, scale);
    }
    internal void Report(ProgressInfo p) => last = p;
    void OnLine(LogLine line)
    {
        pending.Enqueue(line.Text.Length > 2500 ? line with { Text = line.Text[..2500] + "…" } : line);
        while (pending.Count > 600) pending.TryDequeue(out _);
        if (Interlocked.Exchange(ref queued, 1) == 0) Dispatcher.BeginInvoke(DispatcherPriority.Background, Drain);
    }
    void Drain()
    {
        Interlocked.Exchange(ref queued, 0);
        while (pending.TryDequeue(out var line))
        {
            Brush color = (Brush)FindResource(line.Level switch { "ERROR" => "Error", "SUCCESS" => "Mint", "WARNING" => "Accent", _ => "Muted" });
            lines.Add(new(line, color));
            if (lines.Count > 500) lines.RemoveAt(0);
        }
        if (logsOpen && vm.Options.AutoScroll && lines.Count > 0) LogView.ScrollIntoView(lines[^1]);
    }
    async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (started) return; started = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        await Guard(Initialize);
    }
    void ApplyLanguage(string? language)
    {
        Core.Localization.Select(language);
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(Core.Localization.Current.Culture.Name);
        vm.Refresh();
        LogsLabel.Text = Tr(logsOpen ? "HideLogs" : "ShowLogs");
        FooterHint.Text = "";
        selectedNote = null;
        RefreshLauncherNotice();
        loadedSettings?.RefreshLanguage();
    }

    void PreviewLanguage(object sender, RoutedEventArgs e)
    {
        if (languageChoice == null || sender is not RadioButton choice) return;
        ApplyLanguage((string)choice.Tag);
        choice.Focus();
    }

    void ConfirmLanguage(object sender, RoutedEventArgs e) =>
        languageChoice?.TrySetResult(Core.Localization.Current.Language);

    void ChangeLanguage(string language)
    {
        if (vm.Locked || vm.Busy || prompt != null || !Core.Localization.Supported(language)) return;
        string? previous = vm.Options.Language;
        if (language == previous) return;
        try
        {
            vm.Options.Language = language;
            Store.Write(Paths.Config, vm.Options);
            ApplyLanguage(language);
        }
        catch (Exception ex)
        {
            vm.Options.Language = previous;
            ApplyLanguage(previous);
            ReportFailure(ex);
        }
    }

    async Task Initialize()
    {
        vm.Locked = true; vm.Refresh();
        log.Info("Starting " + vm.Launcher);
        vm.Options = await Task.Run(() => Store.LoadSettings(log));
        lifetime.Token.ThrowIfCancellationRequested();
        ApplyLanguage(vm.Options.Language);
        if (vm.Options.Language == null)
        {
            languageChoice = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Screen(LanguagePage);
            IntroEnglish.IsChecked = true;
            if (!IntroEnglish.IsKeyboardFocused) IntroEnglish.Focus();
            try
            {
                vm.Options.Language = await languageChoice.Task.WaitAsync(lifetime.Token);
                Store.Write(Paths.Config, vm.Options);
            }
            finally { languageChoice = null; }
        }
        Screen(Home);
        var result = await Task.Run(() =>
        {
            installs.Recover();
            var app = InstallationDetection.Detect(vm.Options, log);
            if (app != null) log.Info("Detected " + (app.Managed ? "managed" : "external") + " Aseprite " + app.Version);
            return (app, latest: api.CachedRelease(), notes: NotesPage.Read(1));
        });
        lifetime.Token.ThrowIfCancellationRequested();
        vm.Current = result.app; vm.Latest = result.latest;
        if (result.notes != null) history[1] = result.notes;
        UpdatePreview();
        vm.Ready = true; vm.Locked = false; Refresh();
        _ = CheckUpdates(false);
        if (vm.Options.ResumeTag is { } tag && await Ask(Tr("ResumeQuestion"), Tr("ResumeInfo", tag), "Resume", "Later") == "Resume")
            await Build(tag);
        if (!lifetime.IsCancellationRequested && vm.Options.CheckLauncherUpdates && checkLauncher != null)
            _ = CheckLauncher(false);
    }
    async Task CheckUpdates(bool manual)
    {
        vm.Network = "Connecting"; vm.Refresh();
        try
        {
            var r = await checkRelease(lifetime.Token);
            if (lifetime.IsCancellationRequested) return;
            vm.Latest = r; vm.Network = "Online"; UpdatePreview(); vm.Refresh();
            if (vm.Newer || NotesView.IsVisible || string.IsNullOrWhiteSpace(r.Body)) _ = LoadNotes(1);
            log.Info($"Latest stable release: {r.Tag}");
            if (manual)
            {
                vm.Options.RemindAfter = default; Persist();
                if (vm.Newer && !vm.Busy && prompt == null) ShowNotes(r.Tag);
                else if (!vm.Busy && prompt == null) await Ask(Tr("UpdateCheck"), vm.HasApp ? vm.Status + "\n" + Tr("Versions", vm.Version, r.Number) : Tr("LatestVersion", r.Number), "OK");
            }
        }
        catch (Exception ex)
        {
            if (lifetime.IsCancellationRequested) return;
            vm.Network = ex is HttpRequestException or OperationCanceledException ? "Offline" : "GitHub unavailable"; vm.Refresh();
            log.Warn("Release check failed. " + ex.Message);
            if (manual) await Failure(ex, () => CheckUpdates(true));
        }
    }
    void Persist() { Store.Write(Paths.Config, vm.Options); Refresh(); }
    void Refresh()
    {
        vm.Missing = vm.Managed && (!File.Exists(vm.Current!.Exe) || !File.Exists(Path.Combine(vm.Current.Folder, @"data\gui.xml")));
        vm.Refresh(); UpdatePulse();
    }
    void UpdatePulse()
    {
        bool animate = vm.Options.Animations && WindowState != WindowState.Minimized;
        if (!animate) Scene.Source = WorkScene.Source = frames[0];
        pulse.Interval = TimeSpan.FromMilliseconds(vm.Busy ? 205 : 550);
        if (vm.Busy || (animate && IsActive && (Home.IsVisible || LanguagePage.IsVisible) && prompt == null)) pulse.Start();
        else pulse.Stop();
    }
    void Screen(FrameworkElement page)
    {
        if (page != ProgressPage) LeaveGame();
        foreach (var p in new FrameworkElement[] { LanguagePage, Home, SettingsHost, ProgressPage, NotesView }) p.Visibility = p == page ? Visibility.Visible : Visibility.Collapsed;
        if (vm.Options.Animations)
        {
            var a = new DoubleAnimation(.68, 1, TimeSpan.FromMilliseconds(135)) { FillBehavior = FillBehavior.Stop };
            page.BeginAnimation(OpacityProperty, a);
        }
        UpdatePulse();
    }
    void Paint()
    {
        var p = last;
        if (vm.Options.Animations && WindowState != WindowState.Minimized && prompt == null)
        {
            tick = (tick + 1) % 24;
            if (vm.Busy && !Playing) WorkScene.Source = frames[p.Stage == 5 ? tick % 8 : tick % 2];
            else if (LanguagePage.IsVisible) WelcomeScene.Source = frames[tick % 2];
            else Scene.Source = frames[tick % 2];
        }
        if (!vm.Busy) return;
        UpdateGameOffer(p.Stage);
        if (previousStep != p.Stage)
        {
            previousStep = p.Stage;
            for (int i = 0; i < stages.Length; i++)
            {
                var stage = stages[i];
                stage.Visibility = i < firstStage ? Visibility.Collapsed : Visibility.Visible;
                stage.Text = (i < p.Stage ? "✓   " : i == p.Stage ? "●   " : "○   ") + ProgressInfo.StageName(i);
                stage.Foreground = (Brush)FindResource(i < p.Stage ? "Mint" : i == p.Stage ? "Accent" : "Muted");
                stage.FontWeight = i == p.Stage ? FontWeights.SemiBold : FontWeights.Normal;
            }
        }
        int percent = firstStage == 0 ? p.Percent : p.Stage > 8 ? 100 : p.Stage == 7 ? (int)(p.Fraction * 90) : 0;
        Percent.Text = firstStage == 0 || percent > 0 ? percent + "%" : ""; Meter.Value = percent;
        if (NotesView.IsVisible) NotesProgress.Text = $"{ProgressInfo.StageName(p.Stage)}   {percent}%";
        Detail.Text = p.Detail; Detail.ToolTip = p.Detail;
        Rate.Text = p.Bytes > 0 ? $"{UiSize(p.Bytes)}   ·   {UiSize((long)p.Speed)}/s" : "";
        Elapsed.Text = Tr("Elapsed", stopwatch.Elapsed.ToString(@"hh\:mm\:ss"));
        Remaining.Text = p.SecondsLeft is > 0 and < 86400
            ? Tr("Remaining", TimeSpan.FromSeconds(p.SecondsLeft).ToString(@"hh\:mm\:ss")) : Tr("Calculating");
    }
    async Task Guard(Func<Task> action)
    {
        try { await action(); }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception e) { await Failure(e, action); }
    }
    public async void ReportFailure(Exception e)
    {
        if (prompt != null) { log.Error(e.ToString()); return; }
        await Failure(e, null);
    }
    async Task Failure(Exception ex, Func<Task>? retry)
    {
        if (lifetime.IsCancellationRequested) return;
        log.Error(ex.ToString());
        (string issue, string help) = ex switch
        {
            ForgeException a => (a.Message, a.Advice),
            FileNotFoundException => Error("FileMissing"),
            UnauthorizedAccessException => Error("AccessDenied"),
            InvalidDataException => Error("FileInvalid"),
            OperationCanceledException or TimeoutException => Error("Timeout"),
            HttpRequestException => Error("ServerDown"),
            OutOfMemoryException => Error("OutOfMemory"),
            System.Text.Json.JsonException => Error("Unreadable"),
            IOException a when (a.HResult & 65535) == 112 => Error("DriveFull"),
            IOException => Error("IOError"),
            _ => Error("GenericError")
        };
        static (string, string) Error(string key) => (Tr(key), Tr(key + "Help"));
        var buttons = new List<string> { "Close", "ShowDetails", "ShowLogs" };
        if (retry != null && ex is not RestartRequired) buttons.Add("Retry");
        string result = await Ask(Tr("Interrupted"), issue + "\n\n" + help, buttons.ToArray(), ex.ToString());
        if (result == "ShowLogs") SetLogs(true);
        if (result == "Retry" && retry != null) await Guard(retry);
    }
    Task<string> Ask(string title, string text, params string[] buttons) => Ask(title, text, buttons, null);
    async Task<string> Ask(string title, string text, string[] buttons, string? details)
    {
        if (prompt != null) return "Cancel";
        Game?.Suspend();
        prompt = new(TaskCreationOptions.RunContinuationsAsynchronously);
        PromptTitle.Text = title; PromptText.Text = text;
        Consent.Visibility = buttons.Contains("ReadEula") ? Visibility.Visible : Visibility.Collapsed;
        ErrorData.Text = details ?? ""; ErrorData.Visibility = Visibility.Collapsed; DialogActions.Children.Clear();
        foreach (var name in buttons)
        {
            var b = new Button { Content = Tr(name), Tag = name, Margin = new Thickness(5, 3, 0, 2), Padding = new Thickness(12, 5, 12, 8), MinHeight = 36 };
            if (name is "Continue" or "GitHubLink" or "UpdateLauncher" or "BuildAseprite" or "Retry" or "OK" or "Resume" or "Update" or "Launch")
                b.Style = (Style)FindResource("Primary");
            if (name is "Uninstall" or "Remove") b.Background = new SolidColorBrush(Color.FromRgb(157, 58, 79));
            b.Click += (_, _) =>
            {
                if (name == "ShowDetails") { ErrorData.Visibility = Visibility.Visible; PromptScroll.ScrollToEnd(); return; }
                if (name == "ReadEula" && details != null) { OpenLink(details); return; }
                prompt?.TrySetResult(name);
            };
            DialogActions.Children.Add(b);
        }
        Body.IsEnabled = false; SettingsButton.IsHitTestVisible = false;
        Overlay.Visibility = Visibility.Visible; PromptScroll.ScrollToTop(); UpdatePulse();
        ((Button)DialogActions.Children[0]).Focus();
        string result = await prompt.Task;
        prompt = null; Overlay.Visibility = Visibility.Collapsed; Body.IsEnabled = true; SettingsButton.IsHitTestVisible = true; UpdatePulse();
        return result;
    }
    void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || languageChoice != null) return;
        if (launcherDownload != null) CancelLauncher(sender, e);
        else if (prompt != null) prompt.TrySetResult("Cancel");
        else if (Playing) { LeaveGame(); e.Handled = true; }
        else if (logsOpen) SetLogs(false);
        else if (NotesView.IsVisible) BackFromNotes(this, new());
        else if (vm.Editable) Screen(Home);
    }
    void OnClosing(object? sender, CancelEventArgs e)
    {
        if (vm.Busy) { e.Cancel = true; closeWhenDone = true; prompt?.TrySetResult("Cancel"); CancelOperation(this, new()); }
        else if (vm.Locked && !Body.IsEnabled) { e.Cancel = true; FooterHint.Text = Tr("FinishingAction"); }
        else lifetime.Cancel();
    }
    void OnState(object? sender, EventArgs e)
    {
        if (Frame == null) return;
        if (WindowState == WindowState.Minimized) Game?.Suspend();
        Frame.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        UpdatePulse();
    }
    void Minimize(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void CloseWindow(object s, RoutedEventArgs e) => Close();
    void OpenSettings(object s, RoutedEventArgs e)
    {
        if (prompt != null || vm.Busy) return;
        if (SettingsHost.IsVisible) Screen(Home); else ShowSettings(0);
    }
    void ShowSettings(int tab) { Screen(SettingsHost); settingsView.ShowTab(tab); }
    void OpenAdvanced(object s, RoutedEventArgs e) => ShowSettings(1);
    void SaveOptions(object s, RoutedEventArgs e) => Persist();
    static void OpenLink(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "github.com") throw new InvalidDataException("Unsafe URL.");
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
    void ToggleLogs(object s, RoutedEventArgs e) => SetLogs(!logsOpen);
    void SetLogs(bool open)
    {
        if (logsOpen == open) return;
        logsOpen = open;
        if (open)
        {
            Game?.Suspend();
            savedHeight = Height;
            LogPanel.Height = Math.Clamp(MaxHeight - 525, 115, 193);
            if (WindowState == WindowState.Normal) { Height = Math.Min(MaxHeight, Height + LogPanel.Height); Top = Math.Max(SystemParameters.WorkArea.Top, Math.Min(Top, SystemParameters.WorkArea.Bottom - Height)); }
            MinHeight = Math.Min(MaxHeight, 525 + LogPanel.Height);
            Drain();
        }
        else { MinHeight = Math.Min(MaxHeight, 525); if (WindowState == WindowState.Normal) Height = savedHeight; }
        LogPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        FitContent();
        LogsLabel.Text = Tr(open ? "HideLogs" : "ShowLogs");
    }
    string ViewText() => string.Join(Environment.NewLine, lines);
    void CopyLogs(object s, RoutedEventArgs e) { if (lines.Count > 0) Clipboard.SetText(ViewText()); }
    void ClearLogs(object s, RoutedEventArgs e) => lines.Clear();
    void SaveLogs(object s, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = "SpriteForge.log", Filter = Tr("LogFile") };
        if (dialog.ShowDialog(this) == true) File.WriteAllText(dialog.FileName, ViewText());
    }
}
