using SpriteForge.Core.Games;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static SpriteForge.Core.Localization;
using static SpriteForge.Core.Games.MineField;

namespace SpriteForge.Game;

public partial class MineGame : UserControl
{
    readonly MinePixels art = new();
    int selected = -1;
    internal MineField Field { get; private set; } = new();

    public MineGame()
    {
        InitializeComponent();
        Surface.Source = art.Image;
        Loaded += (_, _) => Surface.Focus();
    }

    internal void Open()
    {
        if (Field.Finished) Field = new();
        selected = -1;
        UpdateBoard();
        Surface.Focus();
    }

    void Restart(object sender, RoutedEventArgs e)
    {
        Field = new();
        Open();
    }

    void UpdateBoard()
    {
        Flags.Text = Field.FlagsLeft.ToString("00");
        Safe.Text = $"{Field.Cleared} / {MineField.Size - Mines}";
        Status.Text = Tr(Field.State switch
        {
            MineState.Won => "GameWon", MineState.Lost => "MinesLost",
            MineState.Ready => "MinesFirst", _ => "MinesHint"
        });
        Status.Foreground = (Brush)FindResource(Field.State switch
        {
            MineState.Won => "Mint", MineState.Lost => "Error", _ => "Purple"
        });
        ResetButton.Content = Tr(Field.Finished ? "GameReplay" : "MinesReset");
        art.Draw(Field, selected);
    }

    int IndexAt(MouseEventArgs e)
    {
        Point p = e.GetPosition(Surface);
        int x = (int)Math.Floor(p.X * Columns / Surface.ActualWidth);
        int y = (int)Math.Floor(p.Y * Rows / Surface.ActualHeight);
        return (uint)x < Columns && (uint)y < Rows ? y * Columns + x : -1;
    }

    void Select(int index)
    {
        if (selected == index || Field.Finished) return;
        selected = index;
        art.Draw(Field, selected);
    }

    void PointAt(object sender, MouseEventArgs e) => Select(IndexAt(e));
    void Leave(object sender, MouseEventArgs e) => Select(-1);

    internal void Play(int index, bool flag)
    {
        if (index < 0 || Field.Finished) return;
        Surface.Focus();
        selected = index;
        if (flag) Field.Mark(index); else Field.Reveal(index);
        UpdateBoard();
    }

    void ClickTile(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton is not (MouseButton.Left or MouseButton.Right)) return;
        Play(IndexAt(e), e.ChangedButton == MouseButton.Right);
        e.Handled = true;
    }

    void KeyPressed(object sender, KeyEventArgs e)
    {
        int i = selected < 0 ? Rows / 2 * Columns + Columns / 2 : selected;
        switch (e.Key)
        {
            case Key.Left: Select(i % Columns > 0 ? i - 1 : i); break;
            case Key.Right: Select(i % Columns < Columns - 1 ? i + 1 : i); break;
            case Key.Up: Select(i >= Columns ? i - Columns : i); break;
            case Key.Down: Select(i + Columns < MineField.Size ? i + Columns : i); break;
            case Key.F:
            case Key.Enter:
            case Key.Space:
                if (!e.IsRepeat)
                {
                    if (Field.Finished && e.Key != Key.F) Restart(sender, e);
                    else Play(i, e.Key == Key.F);
                }
                break;
            default: return;
        }
        e.Handled = true;
    }
}
