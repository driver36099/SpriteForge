using SpriteForge.Core;
using static SpriteForge.Core.Localization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpriteForge;

public partial class MainWindow
{
    sealed record VersionRow(ReleaseNote Note, string Number, string Label);
    readonly SortedDictionary<int, NotesPage> history = [];
    string? syncedTag;
    bool loadingNotes;
    int failedPage;
    ReleaseNote? selectedNote;
    Release? buildRelease;

    IEnumerable<ReleaseNote> AllNotes()
    {
        if (vm.Latest is { Stable: true } latest) yield return ReleaseNote.From(latest);
        if (buildRelease is { Stable: true } active) yield return ReleaseNote.From(active);
        foreach (var page in history.Values)
            foreach (var note in page.Items) yield return note;
    }

    string? BodyFor(Release release) => !string.IsNullOrWhiteSpace(release.Body) ? release.Body :
        AllNotes().FirstOrDefault(n => n.Tag == release.Tag && !string.IsNullOrWhiteSpace(n.Text))?.Text;

    string UpdateSummary(Release release)
    {
        string preview = NoteFormatter.Preview(BodyFor(release), 2);
        if (preview.Length > 240) preview = preview[..237] + "…";
        return preview.Length > 0 ? Tr("NewIn", release.Number) + "\n" + preview + "\n\n" : "";
    }

    static string LauncherNotes(Release release)
    {
        string text = string.Join("\n", NoteFormatter.Lines(release.Body).Select(l => (l.Bullet ? "• " : "") + l.Text));
        return text.Length == 0 ? Tr("LauncherAvailable") : Tr("WhatsNew") + "\n\n" + text;
    }

    void UpdatePreview()
    {
        vm.Preview = vm.Latest is { } r ? NoteFormatter.Preview(BodyFor(r), 1) : "";
        if (NotesView.IsVisible) RenderHistory(selectedNote?.Tag);
    }

    async Task LoadNotes(int page, bool retry = false)
    {
        if (loadingNotes || lifetime.IsCancellationRequested || page > 100) return;
        var target = vm.Latest?.Tag;
        if (!retry && page == 1 && target != null && target == syncedTag) return;
        loadingNotes = true;
        failedPage = 0;
        NoteStatus();
        try
        {
            var cached = vm.Network == "Offline" ? NotesPage.Read(page) : null;
            var data = cached ?? await Task.Run(() => api.History(page, lifetime.Token), lifetime.Token);
            if (lifetime.IsCancellationRequested) return;
            history[page] = data;
            if (cached == null && page == 1) syncedTag = target;
            log.Info($"Loaded {data.Items.Length} stable release notes from {(cached == null ? "GitHub" : "disk")} (page {page}).");
        }
        catch (Exception ex)
        {
            if (lifetime.IsCancellationRequested) return;
            failedPage = page;
            log.Warn("Release history unavailable. " + ex.Message);
            if (!history.ContainsKey(page) && NotesPage.Read(page) is { } saved)
            {
                history[page] = saved;
                failedPage = 0;
            }
        }
        finally
        {
            loadingNotes = false;
            if (!lifetime.IsCancellationRequested)
            {
                UpdatePreview();
                vm.Refresh();
            }
        }
    }

    void NoteStatus()
    {
        if (!NotesView.IsVisible) return;
        NotesStatus.Text = Tr(loadingNotes ? "LoadingNotes" : failedPage != 0 ? "AvailableNotes" :
            vm.Network != "Online" ? "SavedNotes" : "OfficialNotes");
        OlderNotes.Content = Tr(failedPage == 0 ? "OlderReleases" : "Retry");
        OlderNotes.IsEnabled = !loadingNotes;
        OlderNotes.Visibility = failedPage != 0 || history.Count is > 0 and < 100 && history.Values.Last().HasMore
            ? Visibility.Visible : Visibility.Collapsed;
    }

    void WhatsNew(object s, RoutedEventArgs e) => ShowNotes(buildRelease?.Tag ?? vm.Latest?.Tag);

    void ShowNotes(string? tag)
    {
        Screen(NotesView);
        RenderHistory(tag);
        if (vm.Busy) Paint();
        if (vm.Network == "Online" || history.Count == 0 || failedPage != 0) _ = LoadNotes(1);
        NotesBack.Focus();
    }

    void RenderHistory(string? tag)
    {
        var rows = ReleaseNote.Merge(AllNotes()).Select(n =>
        {
            bool installed = vm.Current != null && Release.Parse(n.Tag) == Release.Parse(vm.Version);
            string label = installed ? Tr("Installed") : n.Tag == vm.Latest?.Tag ? Tr("Latest") :
                n.Tag == buildRelease?.Tag ? Tr("Building") : n.Date?.ToString(Tr("ShortDate"), Core.Localization.Current.Culture) ?? Tr("Stable");
            return new VersionRow(n, n.Tag.TrimStart('v','V'), label);
        }).ToArray();
        NoteVersions.ItemsSource = rows;
        var selected = rows.FirstOrDefault(row => row.Note.Tag == tag) ?? rows.FirstOrDefault();
        NoteVersions.SelectedItem = selected;
        // WPF can retain an equal item across screens. Refresh the actions even
        // when SelectionChanged did not fire, particularly during an update.
        RenderNote(selected);
        if (selected != null) NoteVersions.ScrollIntoView(selected);
        NoteStatus();
    }

    void LoadOlder(object s, RoutedEventArgs e) => _ = LoadNotes(failedPage != 0 ? failedPage : history.Count + 1, true);

    void ChooseNote(object sender, SelectionChangedEventArgs e)
    {
        if (NoteVersions.SelectedItem is VersionRow row) RenderNote(row);
    }

    void RenderNote(VersionRow? row)
    {
        var note = row?.Note;
        bool update = !vm.Busy && vm.Newer && vm.Managed && !vm.Missing && note?.Tag == vm.Latest?.Tag;
        bool installed = vm.HasApp && Release.Parse(note?.Tag) == Release.Parse(vm.Version);
        NotesAction.Content = Tr(vm.Busy ? "BackToProgress" : update ? "UpdateNow" : !vm.HasApp || vm.Missing ? "BackHome" :
            installed ? "Launch" : "LaunchCurrent");
        NotesLaunch.Visibility = update ? Visibility.Visible : Visibility.Collapsed;
        NotesLink.IsEnabled = note != null;
        if (!vm.Busy) NotesProgress.Text = "";
        NotesTitle.Text = row == null ? "Aseprite" : "Aseprite " + row.Number;
        NotesDate.Text = note?.Date?.ToString(Tr("LongDate"), Core.Localization.Current.Culture) ?? "";
        if (note != null && note == selectedNote) return;
        selectedNote = note;
        NotesBody.Children.Clear();
        NotesScroll.ScrollToTop();
        foreach (var line in NoteFormatter.Lines(note?.Text))
        {
            bool first = NotesBody.Children.Count == 0;
            var block = new DockPanel { Margin = new Thickness(line.Nested ? 19 : 0, line.Heading && !first ? 12 : 0, 0, 7) };
            if (line.Bullet)
                block.Children.Add(new Border { Background = (Brush)FindResource(line.Nested ? "Purple" : "Accent"), Width = 5, Height = 5,
                    Margin = new Thickness(1, 8, 10, 0), VerticalAlignment = VerticalAlignment.Top });
            block.Children.Add(new TextBlock { Text = line.Text, TextWrapping = TextWrapping.Wrap, LineHeight = line.Heading ? 24 : 20,
                FontWeight = line.Heading ? FontWeights.SemiBold : FontWeights.Normal, FontSize = line.Heading ? 16 : 14,
                Foreground = (Brush)FindResource(line.Heading ? "Purple" : "White") });
            NotesBody.Children.Add(block);
        }
        if (NotesBody.Children.Count == 0) NotesBody.Children.Add(new TextBlock
        {
            Text = Tr(note == null ? "NoHistory" : "NoNotes"),
            TextWrapping = TextWrapping.Wrap, LineHeight = 21
        });
    }

    void BackFromNotes(object s, RoutedEventArgs e) => Screen(vm.Busy ? ProgressPage : Home);
    async void LaunchFromNotes(object s, RoutedEventArgs e) => await Guard(Launch);
    async void FromNotes(object s, RoutedEventArgs e)
    {
        if (vm.Busy) { Screen(ProgressPage); return; }
        if (vm.Newer && vm.Managed && !vm.Missing && selectedNote?.Tag == vm.Latest?.Tag) await Guard(() => Build());
        else if (vm.HasApp && !vm.Missing) await Guard(Launch);
        else Screen(Home);
    }
    async void ViewNoteOnline(object s, RoutedEventArgs e) => await Guard(() =>
    {
        if (selectedNote is { } note && Release.Parse(note.Tag) != null)
            OpenLink("https://github.com/aseprite/aseprite/releases/tag/" + note.Tag);
        return Task.CompletedTask;
    });
}
