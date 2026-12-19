using SpriteForge.Core.Games;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using static SpriteForge.Core.Localization;

namespace SpriteForge.Game;

public partial class EmberGame : UserControl
{
    readonly EmberPixels art = new();
    readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Stopwatch clock = new();
    internal EmberRun Run { get; } = new();
    internal bool Ticking => timer.IsEnabled;
    internal Action? ExitRequested;
    int shownScore = -1;

    public EmberGame()
    {
        InitializeComponent();
        World.Source = art.Image;
        timer.Tick += Tick;
        IsVisibleChanged += (_, _) => { if (!IsVisible) Suspend(); };
        Loaded += (_, _) => Surface.Focus();
        Unloaded += (_, _) => Suspend();
    }

    internal void Open()
    {
        Surface.Focus();
        art.Draw(Run);
        UpdateScore();
        ShowState();
    }

    internal void Suspend()
    {
        if (Run.State != RunState.Running) return;
        Run.Pause();
        ShowState();
    }

    void Tick(object? sender, EventArgs e)
    {
        if (!IsVisible || Run.State != RunState.Running) { Suspend(); return; }
        Run.Advance(clock.Elapsed.TotalSeconds);
        clock.Restart();
        art.Draw(Run);
        UpdateScore();
        if (Run.State != RunState.Running) ShowState();
    }

    void UpdateScore()
    {
        if (shownScore == Run.Score) return;
        shownScore = Run.Score;
        Points.Text = Run.Score.ToString("0000");
        Record.Text = Run.Best.ToString("0000");
    }

    void ShowState()
    {
        bool running = Run.State == RunState.Running;
        bool lost = Run.State == RunState.Over;
        Message.Visibility = running ? Visibility.Collapsed : Visibility.Visible;
        MessageTitle.Text = Tr(lost ? "GameOver" : "GamePaused");
        MessageHint.Text = Tr(lost ? "GameRetry" : "GameUnpause");
        PauseButton.Content = Tr(running ? "GamePause" : "GameContinue");
        PauseButton.Visibility = lost ? Visibility.Hidden : Visibility.Visible;
        if (running) { clock.Restart(); timer.Start(); }
        else { timer.Stop(); clock.Reset(); }
    }

    internal void Act()
    {
        bool stopped = Run.State != RunState.Running;
        Run.Act();
        if (stopped) { UpdateScore(); art.Draw(Run); ShowState(); }
    }

    void Jump(object sender, MouseButtonEventArgs e)
    {
        Surface.Focus();
        Act();
        e.Handled = true;
    }

    void GameKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.P)
        {
            if (!e.IsRepeat) TogglePause(sender, e);
            e.Handled = true;
        }
        else if (Surface.IsKeyboardFocused && e.Key is Key.Space or Key.Up)
        {
            if (!e.IsRepeat) Act();
            e.Handled = true;
        }
    }

    void TogglePause(object sender, RoutedEventArgs e)
    {
        if (Run.State == RunState.Running) Suspend();
        else if (Run.State == RunState.Paused) Act();
        Surface.Focus();
    }

    void Leave(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();
}
