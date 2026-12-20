using SpriteForge.Core.Games;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static SpriteForge.Core.Localization;

namespace SpriteForge.Game;

public partial class Arcade : UserControl
{
    internal Action? ExitRequested;
    internal EmberGame? Ember { get; private set; }
    internal SnakeGame? Snake { get; private set; }
    internal MineGame? Mines { get; private set; }
    internal bool InMenu => Panel.Content == null;
    internal string Invitation => Panel.Content switch
    {
        null => "GamePlay",
        EmberGame { Run.State: RunState.Over } or SnakeGame { Run.Finished: true } or MineGame { Field.Finished: true } => "GameReplay",
        _ => "GameContinue"
    };

    public Arcade()
    {
        InitializeComponent();
        EmberCover.Source = EmberPixels.Cover();
        SnakeCover.Source = SnakePixels.Cover();
        MinesCover.Source = MinePixels.Cover();
        ShowMenu();
    }

    void Header(string title, string accent)
    {
        Title.Text = Tr(title);
        Title.Foreground = (Brush)FindResource(accent);
    }

    void ShowMenu()
    {
        Suspend();
        Panel.Content = null;
        Panel.Visibility = MenuButton.Visibility = Visibility.Collapsed;
        Choices.Visibility = Visibility.Visible;
        Header("ArcadeChoice", "White");
        EmberAction.Text = Tr(Ember == null ? "GamePlay" : Ember.Run.State == RunState.Over ? "GameReplay" : "GameContinue");
        SnakeAction.Text = Tr(Snake == null ? "GamePlay" : Snake.Run.Finished ? "GameReplay" : "GameContinue");
        MinesAction.Text = Tr(Mines == null ? "GamePlay" : Mines.Field.Finished ? "GameReplay" : "GameContinue");
    }

    void Choose(object sender, RoutedEventArgs e)
    {
        if (!Choices.IsVisible) return;
        Choices.Visibility = Visibility.Collapsed;
        Panel.Visibility = MenuButton.Visibility = Visibility.Visible;
        if (sender == PickEmber)
        {
            Header("GameName", "Accent");
            Panel.Content = Ember ??= new EmberGame();
        }
        else if (sender == PickSnake)
        {
            Header("SnakeName", "Mint");
            Panel.Content = Snake ??= new SnakeGame();
        }
        else
        {
            Header("MinesName", "Purple");
            Panel.Content = Mines ??= new MineGame();
        }
        Open();
    }

    internal void Open()
    {
        switch (Panel.Content)
        {
            case EmberGame ember:
                if (ember.Run.State != RunState.Running) ember.Act();
                ember.Open();
                break;
            case SnakeGame snake: snake.Open(); break;
            case MineGame mines: mines.Open(); break;
            default: PickEmber.Focus(); break;
        }
    }

    internal void Suspend()
    {
        Ember?.Suspend();
        Snake?.Suspend();
    }

    void Back(object sender, RoutedEventArgs e)
    {
        Button previous = Panel.Content switch { SnakeGame => PickSnake, MineGame => PickMines, _ => PickEmber };
        ShowMenu();
        previous.Focus();
    }

    void Return(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();
}
