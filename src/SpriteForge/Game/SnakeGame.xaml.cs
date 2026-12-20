using SpriteForge.Core.Games;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using static SpriteForge.Core.Localization;

namespace SpriteForge.Game;

public partial class SnakeGame : UserControl
{
    readonly SnakePixels art = new();
    readonly DispatcherTimer timer = new(DispatcherPriority.Background);
    internal SnakeRun Run { get; } = new();
    internal bool Ticking => timer.IsEnabled;

    public SnakeGame()
    {
        InitializeComponent();
        World.Source = art.Image;
        timer.Tick += (_, _) =>
        {
            if (!IsVisible) { Suspend(); return; }
            Run.Step();
            UpdateBoard();
        };
        Loaded += (_, _) => Surface.Focus();
        Unloaded += (_, _) => Suspend();
        IsVisibleChanged += (_, _) => { if (!IsVisible) Suspend(); };
    }

    internal void Open()
    {
        if (Run.Finished) Run.Reset();
        else if (Run.State == SnakeState.Paused) Run.Play();
        UpdateBoard();
        Surface.Focus();
    }

    internal void Suspend()
    {
        timer.Stop();
        if (Run.State != SnakeState.Running) return;
        Run.Pause();
        UpdateBoard();
    }

    void UpdateBoard()
    {
        art.Draw(Run);
        Points.Text = Run.Score.ToString("0000");
        Record.Text = Run.Best.ToString("0000");
        bool playing = Run.State == SnakeState.Running;
        bool ready = Run.State == SnakeState.Ready;
        StartGuide.Visibility = ready ? Visibility.Visible : Visibility.Collapsed;
        Prompt.Visibility = playing || ready ? Visibility.Collapsed : Visibility.Visible;
        ActionButton.Content = Tr(playing ? "GamePause" : ready ? "GamePlay" : Run.Finished ? "GameReplay" : "GameContinue");
        if (playing)
        {
            timer.Interval = TimeSpan.FromMilliseconds(Run.StepMilliseconds);
            timer.Start();
        }
        else
        {
            timer.Stop();
            PromptTitle.Text = Tr(Run.Finished ? Run.State == SnakeState.Won ? "GameWon" : "GameOver" : "GamePaused");
            PromptHint.Text = Tr(Run.Finished ? "GameRetry" : "GameUnpause");
        }
    }

    void Steer(Direction direction)
    {
        Surface.Focus();
        var before = Run.State;
        Run.Turn(direction);
        if (Run.State != before) UpdateBoard();
    }

    void Turn(object sender, RoutedEventArgs e) => Steer(Enum.Parse<Direction>((string)((Button)sender).Tag));

    void Tap(object sender, MouseButtonEventArgs e)
    {
        if (Run.State != SnakeState.Running) Toggle(sender, e);
        else Surface.Focus();
        e.Handled = true;
    }

    void Toggle(object sender, RoutedEventArgs e)
    {
        if (Run.State == SnakeState.Running) Run.Pause();
        else Run.Play();
        UpdateBoard();
        Surface.Focus();
    }

    void KeyPressed(object sender, KeyEventArgs e)
    {
        Direction? direction = e.Key switch
        {
            Key.Up or Key.W or Key.Z => Direction.Up,
            Key.Down or Key.S => Direction.Down,
            Key.Left or Key.A or Key.Q => Direction.Left,
            Key.Right or Key.D => Direction.Right,
            _ => null
        };
        if (direction.HasValue)
        {
            if (!e.IsRepeat) Steer(direction.Value);
            e.Handled = true;
        }
        else if (e.Key == Key.P || (e.Key == Key.Space && Surface.IsKeyboardFocused))
        {
            if (!e.IsRepeat) Toggle(sender, e);
            e.Handled = true;
        }
    }
}
