using SpriteForge.Core;
using SpriteForge.Core.Games;
using SpriteForge.Views;
using SpriteForge.ViewModels;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SpriteForge.VisualTests;

internal static class Program
{
    static string output = "";
    static int exit = 1;
    [STAThread]
    static int Main(string[] args)
    {
        output = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(output);
        Paths.Root = Path.Combine(output, "Test-" + Guid.NewGuid().ToString("N"));
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/SpriteForge;component/Themes/Forge.xaml", UriKind.Relative) });
        app.Startup += async (_, _) =>
        {
            try
            {
                if (args.Length < 2 || args[1] != "language") Store.Write(Paths.Config, new Settings { Language = "en" });
                if (args.Length > 1 && args[1] == "language") await LanguageScreens();
                else if (args.Length > 1 && args[1] == "game") { await GameScreens(); await UpdateScreens(); }
                else if (args.Length > 1 && args[1] == "notes") await Notes(args[2], args.Length > 3 ? args[3] : null);
                else if (args.Length > 1 && args[1] == "launch") await LaunchOffline(args[2]);
                else if (args.Length > 1 && args[1] == "update") await Update(args[2], args.Length > 3 ? args[3] : null);
                else await Screens();
                exit = 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); }
            finally { app.Shutdown(); }
        };
        app.Run();
        return exit;
    }
    static async Task Until(Func<bool> done, int n = 350)
    {
        while (!done() && n-- > 0) await Task.Delay(100);
        if (!done()) throw new TimeoutException("Timed out waiting for the UI.");
    }
    static async Task Snap(MainWindow w, string file, int dpi = 96)
    {
        await Task.Delay(225);
        w.UpdateLayout();
        var root = (FrameworkElement)w.Content;
        int width = (int)Math.Ceiling(root.ActualWidth * dpi / 96);
        int height = (int)Math.Ceiling(root.ActualHeight * dpi / 96);
        var target = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
        target.Render(root);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(target));
        using var outputFile = File.Create(Path.Combine(output, file + ".png")); png.Save(outputFile);
        Console.WriteLine($"PASS  {file}  {width} x {height}");
    }
    static void Click(FrameworkElement scope, string handler)
    {
        var b = (Button)scope.FindName(handler);
        if (!b.IsEnabled) throw new Exception(handler + " is disabled.");
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static async Task UpdateScreens()
    {
        var next = new Release("v99.0.0", false, false, "Offline test notes", []);
        Asset Part(string name) => new(name, 384, $"https://github.com/{LauncherUpdateService.Repository}/releases/download/{next.Tag}/{name}", null);
        next = next with { Assets = [Part("SpriteForge.exe"), Part("SpriteForge.exe.sig")] };
        var gate = new TaskCompletionSource<Release?>(TaskCreationOptions.RunContinuationsAsynchronously);
        int checks = 0;
        MainWindow Open(bool enabled)
        {
            Store.Write(Paths.Config, new Settings { Language = "fr", CheckLauncherUpdates = enabled });
            var w = new MainWindow(_ => throw new System.Net.Http.HttpRequestException("Offline test"),
                _ => { checks++; return gate.Task; })
            {
                ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual,
                Top = -3000, Left = -3000
            };
            w.Show();
            return w;
        }
        var w = Open(false);
        await Until(() => ((MainViewModel)w.DataContext).Ready);
        if (checks != 0) throw new Exception("Auto-check preference ignored");
        w.Close();
        Console.WriteLine("PASS  Disabled auto-check makes no call");
        w = Open(true);
        await Until(() => checks == 1, 25);
        gate.SetResult(next);
        await Until(() => w.LauncherNotice.IsVisible, 25);
        if (!LauncherUpdateService.Enabled)
        {
            if (w.Overlay.IsVisible || w.UpdatingLauncher.IsVisible)
                throw new Exception("Without a public key the automatic check is informational only");
            Click(w, "LauncherNotice");
        }
        await Until(() => w.Overlay.IsVisible, 25);
        string label = LauncherUpdateService.Enabled ? "Installer et redémarrer" : "Voir sur GitHub";
        if (!w.PromptText.Text.Contains("Offline test notes") || !w.LauncherNotice.IsVisible ||
            w.DialogActions.Children.Count != 2 || ((Button)w.DialogActions.Children[1]).Content.ToString() != label)
            throw new Exception("Missing launcher notes or wrong update action");
        await Snap(w, "updater-fr");
        ((Button)w.DialogActions.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Until(() => !w.Overlay.IsVisible);
        if (!w.LauncherNotice.IsVisible || !w.Home.IsVisible || w.UpdatingLauncher.IsVisible)
            throw new Exception("Deferring an update should leave the launcher usable");
        Console.WriteLine("PASS  Update detected with notes, deferral and action: " + label);
        Click(w, "LauncherNotice");
        await Until(() => w.Overlay.IsVisible);
        ((Button)w.DialogActions.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Until(() => !w.Overlay.IsVisible);
        w.Close();
        gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        w = Open(true);
        await Until(() => checks == 2, 25);
        await w.Operation("Test", 0, async ct =>
        {
            gate.SetResult(next);
            await Until(() => w.LauncherNotice.Visibility == Visibility.Visible, 25);
            if (w.Overlay.IsVisible || w.LauncherNotice.IsEnabled || ct.IsCancellationRequested)
                throw new Exception("Late update interrupted an active build.");
        });
        if (!w.LauncherNotice.IsEnabled) throw new Exception("Update unavailable after build");
        Console.WriteLine("PASS  Background check never interrupts an active build");
        w.Close();
    }

    static async Task GameScreens()
    {
        static void Check(bool success, string name)
        {
            if (!success) throw new InvalidOperationException(name);
            Console.WriteLine("PASS  " + name);
        }
        var release = new Release("v1.3.18.7", false, false, "Cached notes", []);
        Store.Write(NotesPage.PathFor(1), NotesPage.From([release], null));
        foreach (var language in new[] { "fr", "en" })
        {
            Store.Write(Paths.Config, new Settings { Language = language, Animations = false });
            var w = new MainWindow(_ => throw new System.Net.Http.HttpRequestException("Offline test"))
            {
                ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual,
                Top = -3000, Left = -3000
            };
            w.Show();
            if (language == "fr") { w.Width = w.MinWidth; w.Height = w.MinHeight; }
            var vm = (MainViewModel)w.DataContext;
            await Until(() => vm.Ready && vm.Network == "Offline");
            await w.Operation(Core.Localization.Tr("Installing"), 0, async ct =>
            {
                Check(!w.GameInvite.IsVisible && w.Game == null, "No game before consent");
                w.BeginBuildExtras(release);
                w.Report(new(1));
                await Until(() => w.Percent.Text == "3%");
                Check(!w.GameInvite.IsVisible, "No game during tool setup");
                w.Report(new(4, 0, "CMake"));
                await Until(() => w.GameInvite.IsVisible, 25);
                await Snap(w, "invite-" + language);
                Check(w.Game == null && w.Percent.Text == "25%", "Game loads only on request");
                Click(w, "GameInvite");
                var arcade = w.Game!;
                Check(arcade.InMenu && arcade.Ember == null && arcade.Snake == null && arcade.Mines == null,
                    "Three choices, no active games");
                await Snap(w, "menu-" + language);
                if (language == "en")
                {
                    w.Width = 1080; w.Height = 720;
                    await Snap(w, "menu-wide");
                    w.Width = 790; w.Height = 552;
                }
                Click(arcade, "PickMines");
                var mines = arcade.Mines!;
                Check(mines.Field.State == MineState.Ready && arcade.Snake == null && arcade.Ember == null,
                    "Minesweeper loads on demand");
                mines.Play(60, false);
                var bomb = Enumerable.Range(0, MineField.Size).First(mines.Field.IsMine);
                mines.Play(bomb, true);
                Check(mines.Field.IsMarked(bomb) && mines.Field.IsOpen(60), "Safe opening and placed flag");
                await Snap(w, "mines-" + language);
                Click(arcade, "MenuButton");
                Click(arcade, "PickSnake");
                var snake = arcade.Snake!;
                Check(!snake.Ticking && snake.Run.State == SnakeState.Ready, "Snake waits for input");
                await Snap(w, "snake-start-" + language);
                Click(snake, "RightButton");
                await Until(() => snake.Run.Score == 10, 40);
                Click(snake, "UpButton");
                await Until(() => snake.Run.Heading == Direction.Up, 15);
                Click(snake, "LeftButton");
                await Until(() => snake.Run.Heading == Direction.Left, 15);
                await Snap(w, "snake-" + language);
                Click(snake, "ActionButton");
                Check(!snake.Ticking && snake.Run.State == SnakeState.Paused, "Snake pauses");
                Click(snake, "ActionButton");
                Click(arcade, "MenuButton");
                Check(!snake.Ticking && arcade.InMenu, "Menu suspends Snake");
                await Snap(w, "resume-" + language);
                Click(arcade, "PickMines");
                Check(mines.Field.IsMarked(bomb) && mines.Field.IsOpen(60), "Changing games preserves the minefield");
                mines.Play(bomb, true);
                mines.Play(bomb, false);
                Check(mines.Field.State == MineState.Lost && !ct.IsCancellationRequested, "Mine ends the game only");
                await Snap(w, "mine-lost-" + language);
                Click(mines, "ResetButton");
                Check(mines.Field.State == MineState.Ready && mines.Field.FlagsLeft == MineField.Mines, "New minefield");
                Click(arcade, "MenuButton");
                Click(arcade, "PickEmber");
                await Until(() => arcade.Ember?.Run.Seconds > .65, 20);
                var game = arcade.Ember!;
                Check(!snake.Ticking, "No hidden Snake timer during Ember Dash");
                Check(game.Ticking && w.CancelButton.IsEnabled && w.BuildNotes.IsVisible, "Build controls remain available");
                w.Report(new(5, .5));
                await Until(() => w.Percent.Text == "61%", 20);
                Check(w.OperationTitle.Text == ProgressInfo.StageName(5), "Live progress during play");
                await Until(() => game.Run.Seconds > 2.08, 30);
                game.Act();
                await Snap(w, "game-" + language);
                Click(game, "PauseButton");
                Check(!game.Ticking && game.Run.State == RunState.Paused, "Paused timer stopped");
                await Snap(w, "pause-" + language);
                Click(game, "PauseButton");
                Click(w, "BuildNotes");
                Check(!game.Ticking && w.NotesView.IsVisible, "Reading notes pauses play");
                Click(w, "NotesBack");
                Check(w.ProgressDetails.IsVisible && !w.GameHost.IsVisible, "Notes return to the build");
                Click(w, "GameInvite");
                Check(game.Ticking, "Return resumes the same round in one click");
                await Until(() => game.Run.State == RunState.Over, 55);
                Check(!game.Ticking && !ct.IsCancellationRequested, "Losing does not cancel the build");
                await Snap(w, "retry-" + language);
                game.Act();
                Click(arcade, "ReturnButton");
                Check(w.ProgressDetails.IsVisible && !game.Ticking && !ct.IsCancellationRequested, "Back keeps compilation running");
                Click(w, "GameInvite");
                Click(arcade, "MenuButton");
                Click(arcade, "PickSnake");
                Check(snake.Ticking && snake.Run.Score >= 10 && !game.Ticking, "Resume Snake with score and only one timer");
                Click(w, "BuildNotes");
                Check(!snake.Ticking && w.NotesView.IsVisible, "Reading release notes pauses Snake");
                Click(w, "NotesBack");
                Click(w, "GameInvite");
                Check(snake.Ticking, "Resume from build with one click");
                if (language == "en")
                {
                    Click(w, "CancelButton");
                    Check(ct.IsCancellationRequested && !game.Ticking && !snake.Ticking && w.Game == null, "Cancel tears down the game");
                }
                else
                {
                    w.Report(new(6));
                    await Until(() => w.Percent.Text == "93%" && w.GameInvite.Visibility == Visibility.Collapsed, 20);
                    Check(!game.Ticking && !snake.Ticking && w.ProgressDetails.IsVisible, "Verification returns to progress");
                }
            });
            Check(w.Game == null && w.Home.IsVisible && !vm.Busy, "No game left after operation");
            w.Close();
        }
    }

    static async Task LanguageScreens()
    {
        static void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException(description);
            Console.WriteLine("PASS  " + description);
        }
        static MainWindow Open()
        {
            var window = new MainWindow(_ => throw new System.Net.Http.HttpRequestException("Offline test"))
            {
                ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual,
                Top = -3000, Left = -3000
            };
            window.Show();
            return window;
        }
        var first = Open();
        await Until(() => first.LanguagePage.IsVisible);
        Check(first.IntroEnglish.IsChecked == true && first.ContinueButton.Content.ToString() == "Continue", "English preselected");
        await Snap(first, "language-en");
        first.IntroFrench.IsChecked = true;
        await Until(() => first.ContinueButton.Content.ToString() == "Continuer", 20);
        await Snap(first, "language-fr");
        await Snap(first, "language-fr-144", 144);
        Check(!File.Exists(Paths.Config), "Preview is not saved before confirmation");
        first.Close();

        File.WriteAllText(Paths.Config, """{"Animations":false,"Profile":"Eco","KeepBuild":true}""");
        Store.Write(NotesPage.PathFor(1), new NotesPage([new("v1.3.18.7", new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero), "Original release notes")], false, null));
        var w = Open();
        w.Width = w.MinWidth; w.Height = w.MinHeight;
        var vm = (MainViewModel)w.DataContext;
        await Until(() => w.LanguagePage.IsVisible);
        Check(w.IntroEnglish.IsChecked == true, "No preference saved on close");
        w.IntroFrench.IsChecked = true;
        Click(w, "ContinueButton");
        await Until(() => vm.Ready && vm.Network == "Offline");
        Check(Store.Read<Settings>(Paths.Config) is { Language: "fr", Profile: "Eco", KeepBuild: true, Animations: false }, "Existing settings preserved after confirmation");
        Check(vm.NetworkLabel == "Hors ligne" && w.LogsLabel.Text == "Afficher le journal", "French home and footer");
        await Snap(w, "home-fr");
        Click(w, "NewButton");
        await Until(() => w.NotesDate.Text.Length > 0);
        Check(w.NotesDate.Text.Contains("décembre") && w.NotesStatus.Text == "Notes enregistrées", "Localized notes and date");
        Check(w.NotesBody.Children.Count == 1, "Cached release body shown");
        await Snap(w, "notes-fr");
        Click(w, "NotesBack");
        // Exercise the real prompts and progress screen offline without a download or installation.
        var release = new Release("v1.3.18.7", false, false, "Original release notes", []);
        var source = new Asset("test", 1, "", null);
        var plan = new BuildPlan(new(release, source, "m124-08a5439a6b", source), new(null, null, null, false),
            [], 4, 120 * 1024 * 1024, 13L * 1024 * 1024 * 1024);
        var review = w.ReviewBuild(plan, true);
        await Until(() => w.Overlay.IsVisible);
        await Snap(w, "review-fr");
        Check(w.PromptText.Text.Contains("Nouveautés de la version") && w.PromptText.Text.Contains("13 Gio") && w.Consent.IsVisible,
            "Translated summary, units and EULA notice");
        var actions = w.DialogActions.Children.OfType<Button>().ToArray();
        Check(actions[1].Content.ToString() == "Lire la licence" && actions[2].Content.ToString() == "Compiler Aseprite", "French consent controls");
        actions[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!await review && !File.Exists(Paths.Manifest), "French cancellation never starts installation");
        vm.Latest = release;
        vm.Current = new(Paths.DefaultInstall, "1.3.18.6", "v1.3.18.6", true, DateTimeOffset.UtcNow, [], []);
        vm.Refresh();
        await Snap(w, "update-fr");
        Click(w, "SettingsButton");
        await Snap(w, "managed-fr");
        Click(w, "SettingsButton");
        await w.Operation(Core.Localization.Tr("Updating"), 0, async _ =>
        {
            w.Report(new(4, 0, "CMake"));
            await Until(() => w.Percent.Text == "25%");
            await Snap(w, "progress-fr");
            w.BuildNotes.Visibility = Visibility.Visible;
            Click(w, "BuildNotes");
            Check(w.NotesProgress.Text.Contains("Configuration de CMake") && w.NotesAction.Content.ToString() == "Retour au suivi",
                "Localized stage and progress controls");
            await Snap(w, "progress-notes-fr");
            Click(w, "NotesAction");
            vm.Current = null;
        });
        w.Close();

        w = Open();
        vm = (MainViewModel)w.DataContext;
        await Until(() => vm.Ready && vm.Network == "Offline");
        Check(!w.LanguagePage.IsVisible && vm.Options.Language == "fr" && vm.NetworkLabel == "Hors ligne", "Saved choice bypasses picker on restart");
        w.Width = w.MinWidth; w.Height = w.MinHeight;
        Click(w, "SettingsButton");
        var settings = (SettingsView)w.SettingsHost.Content;
        Check(settings.French.IsChecked == true && settings.Tabs.Children.Count == 4, "Four sections and French selected");
        await Snap(w, "general-fr");
        settings.ShowTab(1);
        Check(settings.Eco.IsChecked == true && !settings.BuildOptions.IsExpanded && settings.Eco.Content.ToString() == "Éco", "Advanced settings start collapsed, persisted profile uses a stable identifier");
        settings.Balanced.IsChecked = true;
        Check(Store.Read<Settings>(Paths.Config) is { Profile: "Balanced", Jobs: 0 }, "French profile writes stable English identifier");
        await Snap(w, "build-fr");
        settings.BuildOptions.IsExpanded = true;
        await Snap(w, "advanced-fr");
        Check(settings.Scroll.ScrollableHeight < 2, "All build options fit the minimum window");
        if (settings.FewerJobs.IsEnabled) Click(settings, "FewerJobs");
        else if (settings.MoreJobs.IsEnabled) Click(settings, "MoreJobs");
        if (settings.AutoJobs.IsEnabled) Click(settings, "AutoJobs");
        Check(vm.Options.Jobs == 0, "Automatic parallelism restored");
        settings.ShowTab(2);
        await Until(() => settings.BuildSize.Text != "…");
        Check(!settings.ClearBuild.IsEnabled && !settings.RemoveBackup.IsEnabled, "Empty cleanup actions disabled");
        await Snap(w, "storage-fr");
        settings.StorageOptions.IsExpanded = true;
        settings.Scroll.ScrollToBottom();
        await Snap(w, "cleanup-fr");
        settings.ShowTab(3);
        settings.Diagnostics.IsExpanded = true;
        await Snap(w, "help-fr");
        settings.About.IsExpanded = true;
        settings.Scroll.ScrollToBottom();
        await Snap(w, "about-fr");
        Click(settings, "LicenseButton");
        Check(w.PromptTitle.Text == "Licences", "French license dialog");
        ((Button)w.DialogActions.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Until(() => !w.Overlay.IsVisible);
        settings.ShowTab(0);
        settings.English.IsChecked = true;
        await Until(() => w.LogsLabel.Text == "Show Logs", 20);
        Check(vm.NetworkLabel == "Offline" && Store.Read<Settings>(Paths.Config)!.Language == "en", "Live English switch and persistence");
        await Snap(w, "general-en");
        settings.French.IsChecked = true;
        await Until(() => w.LogsLabel.Text == "Afficher le journal", 20);
        Check(settings.Balanced.Content.ToString() == "Équilibré", "Hidden settings updated");
        Click(settings, "BackButton");
        Click(w, "LogButton");
        Check(w.LogsLabel.Text == "Masquer le journal", "Logs toggle localized");
        Click(w, "LogButton");
        w.ReportFailure(new UnauthorizedAccessException("Test"));
        await Until(() => w.Overlay.IsVisible);
        Check(w.PromptTitle.Text == "Opération interrompue" && w.PromptText.Text.Contains("Windows a refusé"), "Localized error and instructions");
        await Snap(w, "error-fr");
        ((Button)w.DialogActions.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Until(() => !w.Overlay.IsVisible);
        w.Close();
        Store.Write(Paths.Config, new Settings());
        var english = Open();
        await Until(() => english.LanguagePage.IsVisible);
        Click(english, "ContinueButton");
        await Until(() => ((MainViewModel)english.DataContext).Ready);
        Check(Store.Read<Settings>(Paths.Config)?.Language == "en", "Default English confirmation");
        english.Close();
    }
    static async Task Screens()
    {
        MainWindow w = new();
        w.Show();
        var vm = (MainViewModel)w.DataContext;
        await Until(() => vm.Ready && vm.Network != "Connecting");
        foreach (int dpi in new[] { 96, 120, 144, 192 }) await Snap(w, "home-" + dpi, dpi);
        Click(w, "SettingsButton");
        var settings = (SettingsView)((ContentControl)w.FindName("SettingsHost")).Content;
        for (int i = 0; i < 4; i++) { settings.ShowTab(i); await Snap(w, "settings-" + i); }
        settings.About.IsExpanded = true;
        Click(settings, "LicenseButton");
        await Snap(w, "licenses");
        if (((TextBlock)w.FindName("PromptTitle")).Text != "Licenses") throw new InvalidOperationException("Licenses not loaded.");
        ((Button)((WrapPanel)w.FindName("DialogActions")).Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(150);
        Click(w, "SettingsButton");
        Click(w, "LogButton");
        await Snap(w, "logs");
        Click(w, "LogButton");
        if (vm.Current == null)
        {
            Click(w, "InstallButton");
            await Snap(w, "progress");
            await Until(() => ((UIElement)w.FindName("Overlay")).IsVisible);
            await Snap(w, "review");
            var buttons = (WrapPanel)w.FindName("DialogActions");
            var cancel = buttons.Children.OfType<Button>().SingleOrDefault(b => b.Content.ToString() == "Cancel");
            if (cancel == null) throw new InvalidOperationException(((TextBlock)w.FindName("PromptText")).Text);
            cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(() => !vm.Busy);
            if (File.Exists(Paths.Manifest)) throw new Exception("Unexpected installation after cancelling review.");
        }
        Click(w, "NewButton"); await Snap(w, "notes");
        w.Close();
    }
    static async Task Update(string bin, string? response)
    {
        using var log = new ForgeLog();
        var svc = new InstallationService(log, _ => { });
        var app = await svc.Install(bin, Paths.DefaultInstall, "v" + InstallationDetection.Locate(bin).Version, ["Integration"], null, default);
        var w = response == null ? new MainWindow() : new MainWindow(_ => Task.FromResult(Store.Read<Release>(response)!));
        w.Show();
        var vm = (MainViewModel)w.DataContext;
        await Until(() => vm.Ready && vm.Network == "Online");
        if (!vm.Offer) throw new Exception("Missing update offer");
        await Snap(w, "update");
        w.Width = w.MinWidth; w.Height = w.MinHeight;
        await Snap(w, "update-small");
        w.Close();
        svc.Uninstall(app);
    }
    static async Task Notes(string bin, string? cache)
    {
        using var log = new ForgeLog();
        var svc = new InstallationService(log, _ => { });
        var app = await svc.Install(bin, Paths.DefaultInstall, "v" + InstallationDetection.Locate(bin).Version, ["Integration"], null, default);
        var api = new GitHubReleaseService();
        var latest = await api.Latest(default);
        var gate = new TaskCompletionSource<Release>(TaskCreationOptions.RunContinuationsAsynchronously);
        var w = new MainWindow(_ => gate.Task);
        w.Show();
        var vm = (MainViewModel)w.DataContext;
        await Until(() => vm.Ready);
        // Only the UI's installed version is simulated. The verified files and
        // manifest stay at the installed version, and this trial cancels at CMake.
        vm.Current = app with { Version = "1.3.18.6", Tag = "v1.3.18.6" };
        gate.SetResult(latest);
        await Until(() => vm.Offer && File.Exists(Path.Combine(Paths.Root, "notes-1.json")));
        if (vm.Preview.Length == 0) throw new Exception("Missing automatic preview");
        await Snap(w, "update-preview");
        Click(w, "NewButton");
        var versions = (ListBox)w.FindName("NoteVersions");
        var name = (TextBlock)w.FindName("NotesTitle");
        await Until(() => versions.Items.Count > 1 && name.Text.Contains(latest.Number));
        if (!((Button)w.FindName("NotesLaunch")).IsVisible) throw new Exception("Missing launch option");
        foreach (var dpi in new[] { 96, 120, 144, 192 }) await Snap(w, "releases-" + dpi, dpi);
        w.Width = w.MinWidth; w.Height = w.MinHeight;
        versions.SelectedIndex = 1;
        if (name.Text.Contains(latest.Number)) throw new Exception("Release selection did not change");
        var chosen = name.Text;
        await Snap(w, "releases-older");
        int first = versions.Items.Count;
        Click(w, "OlderNotes");
        await Until(() => versions.Items.Count > first);
        if (name.Text != chosen) throw new Exception("Loading more notes lost the selection");
        Console.WriteLine($"PASS  {first} releases -> {versions.Items.Count}, selection retained");
        versions.SelectedIndex = 0;
        await Snap(w, "releases-small");
        if (cache != null)
        {
            var tools = await ToolDetection.Detect(default);
            if (tools.NeedsVisualStudio || tools.CMake == null || tools.Ninja == null)
                throw new Exception("Cancellation test requires installed tools.");
            var recipe = await api.Resolve(latest, default);
            Directory.CreateDirectory(Paths.DefaultCache);
            foreach (var asset in new[] { recipe.Source, recipe.Skia })
            {
                string path = Path.Combine(cache, DownloadService.Key(asset));
                if (!DownloadService.Valid(path, asset)) throw new Exception("Verified archive required.");
                File.Copy(path, Path.Combine(Paths.DefaultCache, Path.GetFileName(path)));
            }
            Click(w, "NotesAction");
            await Until(() => ((FrameworkElement)w.FindName("Overlay")).IsVisible, 600);
            var review = ((TextBlock)w.FindName("PromptText")).Text;
            if (!review.Contains("What's new in " + latest.Number)) throw new Exception(review);
            await Snap(w, "review-notes");
            ((WrapPanel)w.FindName("DialogActions")).Children.OfType<Button>().Single(b => b.Content.ToString() == "Build Aseprite")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(() => ((Button)w.FindName("BuildNotes")).IsVisible);
            Click(w, "BuildNotes");
            var progress = (TextBlock)w.FindName("NotesProgress");
            await Until(() => progress.Text.Contains("Configuring CMake"), 1500);
            await Task.Delay(4800);
            if (((Button)w.FindName("NotesAction")).Content.ToString() != "Back to progress" || ((Button)w.FindName("NotesLaunch")).IsVisible)
                throw new Exception("Stale update actions while building");
            await Snap(w, "releases-progress");
            Click(w, "NotesAction");
            await Snap(w, "configuring");
            Click(w, "CancelButton");
            await Until(() => !vm.Busy, 700);
            if (!((TextBlock)w.FindName("FooterHint")).Text.Contains("cancelled")) throw new Exception("Did not cancel");
            if (Paths.WorkFolders(Paths.Build).Any()) throw new Exception("Cancelled build not cleaned up.");
            await svc.Verify(app, default);
            Console.WriteLine("PASS  Cancelled during CMake. Installation preserved.");
        }
        var previous = vm.Current;
        vm.Current = app;
        vm.Refresh();
        w.ShowInstalled(previous);
        if (!((FrameworkElement)w.FindName("NotesView")).IsVisible || ((Button)w.FindName("NotesAction")).Content.ToString() != "Launch Aseprite"
            || !name.Text.Contains(app.Version) || ((Button)w.FindName("NotesLaunch")).IsVisible)
            throw new Exception("Missing release notes or stale controls after an update");
        await Snap(w, "releases-installed");
        Console.WriteLine("PASS  Update completion view selects the installed version");
        w.Close();
        var offline = new MainWindow(_ => throw new System.Net.Http.HttpRequestException("Offline test"));
        offline.Show();
        await Until(() => ((MainViewModel)offline.DataContext).Network == "Offline");
        Click(offline, "NewButton");
        var saved = (ListBox)offline.FindName("NoteVersions");
        if (saved.Items.Count != first) throw new Exception("Offline history missing");
        await Snap(offline, "releases-offline");
        Click(offline, "OlderNotes");
        await Until(() => saved.Items.Count > first, 20);
        Console.WriteLine("PASS  Offline pagination from disk");
        Click(offline, "NotesBack");
        if (!((Button)offline.FindName("InstallButton")).IsVisible) throw new Exception("Back failed");
        offline.Close();
        svc.Uninstall(app);
        Console.WriteLine("PASS  Offline history, navigation and cleanup");
    }
    static async Task LaunchOffline(string bin)
    {
        using var log = new ForgeLog();
        var svc = new InstallationService(log, _ => { });
        var app = await svc.Install(bin, Paths.DefaultInstall, "v" + InstallationDetection.Locate(bin).Version, ["Integration"], null, default);
        File.WriteAllText(Path.Combine(app.Folder, "aseprite.ini"), "");
        var w = new MainWindow(_ => throw new System.Net.Http.HttpRequestException("Offline test"));
        bool closed = false;
        w.Closed += (_, _) => closed = true;
        w.Show();
        var vm = (MainViewModel)w.DataContext;
        await Until(() => vm.Ready && vm.Network == "Offline");
        await Snap(w, "offline");
        if (vm.Primary != "Launch Aseprite") throw new Exception(vm.Primary);
        Click(w, "InstallButton");
        await Until(() => closed);
        var child = Process.GetProcessesByName("aseprite").Single(p => Paths.Same(p.MainModule!.FileName, app.Exe));
        Console.WriteLine($"PASS  Aseprite window {child.MainWindowTitle}, launcher window closed: {closed}");
        await Task.Delay(1800);
        if (!child.CloseMainWindow() || !child.WaitForExit(15000)) throw new Exception("The isolated test window did not close normally.");
        svc.Uninstall(app);
    }
}
