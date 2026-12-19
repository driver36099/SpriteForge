using SpriteForge.Core;
using System.Windows;
using static SpriteForge.Core.Localization;

namespace SpriteForge;

public partial class MainWindow
{
    readonly Func<CancellationToken, Task<Release?>>? checkLauncher;
    Release? launcherRelease;
    CancellationTokenSource? launcherDownload;
    bool checkingLauncher;

    void RefreshLauncherNotice()
    {
        LauncherNotice.Visibility = launcherRelease == null ? Visibility.Collapsed : Visibility.Visible;
        if (launcherRelease != null) LauncherNotice.Content = Tr("LauncherNotice", launcherRelease.Number);
    }

    async Task CheckLauncher(bool manual)
    {
        if (checkLauncher == null || lifetime.IsCancellationRequested) return;
        if (checkingLauncher)
        {
            if (manual) FooterHint.Text = Tr("LauncherCheck");
            return;
        }
        checkingLauncher = true;
        if (manual) FooterHint.Text = Tr("LauncherCheck");
        try
        {
            var release = await checkLauncher(lifetime.Token);
            if (lifetime.IsCancellationRequested || (!manual && !vm.Options.CheckLauncherUpdates)) return;
            launcherRelease = release;
            RefreshLauncherNotice();
        }
        catch (Exception ex)
        {
            if (lifetime.IsCancellationRequested) return;
            log.Warn("SpriteForge update check failed. " + ex.Message);
            if (manual) throw;
            return;
        }
        finally
        {
            checkingLauncher = false;
            if (FooterHint.Text == Tr("LauncherCheck")) FooterHint.Text = "";
        }
        // Never interrupt a build, a dialog or a user who has already navigated
        // away. The notice stays available when they are ready.
        if (!vm.Editable || prompt != null) return;
        if (launcherRelease is not { } available)
        {
            if (manual) await Ask("SpriteForge", Tr("UpToDate"), "OK");
            return;
        }
        if (!manual && (!Home.IsVisible || logsOpen || !LauncherUpdateService.Enabled || !LauncherUpdateService.HasPackage(available))) return;
        if (!manual && vm.Options.InstallLauncherUpdates)
            await Guard(() => InstallLauncher(available));
        else await Guard(OfferLauncher);
    }

    async void ReviewLauncher(object sender, RoutedEventArgs e) => await Guard(OfferLauncher);

    async Task OfferLauncher()
    {
        if (launcherRelease is not { } release || !vm.Editable || prompt != null || lifetime.IsCancellationRequested) return;
        if (!LauncherUpdateService.Enabled)
        {
            string notes = Tr("LauncherManual") + "\n\n" + LauncherNotes(release);
            if (await Ask(Tr("LauncherNotice", release.Number), notes, "Later", "GitHubLink") == "GitHubLink"
                && !lifetime.IsCancellationRequested)
                OpenLink($"https://github.com/{LauncherUpdateService.Repository}/releases/tag/{release.Tag}");
            return;
        }
        if (!LauncherUpdateService.HasPackage(release))
            throw new ForgeException(Tr("LauncherIncomplete"), Tr("LauncherIncompleteHelp"));
        string text = Tr("LauncherConsent") + "\n\n" + LauncherNotes(release);
        if (await Ask(Tr("LauncherNotice", release.Number), text, "Later", "UpdateLauncher") != "UpdateLauncher"
            || !vm.Editable || lifetime.IsCancellationRequested) return;

        await InstallLauncher(release);
    }

    async Task InstallLauncher(Release release)
    {
        if (!vm.Editable || prompt != null || lifetime.IsCancellationRequested) return;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        IProgress<ProgressInfo> progress = new Progress<ProgressInfo>(p =>
        {
            if (launcherDownload != cts) return;
            if (p.Detail == "restart")
            {
                StopLauncher.IsEnabled = false;
                LauncherStep.Text = Tr("LauncherRestart");
                return;
            }
            if (p.Detail != "SpriteForge.exe") return;
            LauncherMeter.Value = (int)(p.Fraction * 100);
            LauncherBytes.Text = $"{UiSize(p.Bytes)}   ·   {UiSize((long)p.Speed)}/s";
        });
        var updater = new LauncherUpdateService(new GitHubReleaseService(), log, progress.Report);
        launcherDownload = cts;
        LauncherStep.Text = Tr("LauncherBusy", release.Number);
        LauncherBytes.Text = "";
        LauncherMeter.Value = 0;
        StopLauncher.IsEnabled = true;
        UpdatingLauncher.Visibility = Visibility.Visible;
        try
        {
            await Exclusive(() => Task.Run(() => updater.Start(release, cts.Token), cts.Token));
            Close();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            FooterHint.Text = Tr("Cancelled");
        }
        finally
        {
            launcherDownload = null;
            UpdatingLauncher.Visibility = Visibility.Collapsed;
        }
    }

    void CancelLauncher(object sender, RoutedEventArgs e)
    {
        StopLauncher.IsEnabled = false;
        launcherDownload?.Cancel();
    }
}
