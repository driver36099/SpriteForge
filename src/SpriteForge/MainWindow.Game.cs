using SpriteForge.Core;
using SpriteForge.Game;
using System.Windows;
using static SpriteForge.Core.Localization;

namespace SpriteForge;

public partial class MainWindow
{
    string operationCaption = "";
    internal Arcade? Game => GameHost.Content as Arcade;
    bool Playing => GameHost.Visibility == Visibility.Visible;

    internal void BeginBuildExtras(Release release)
    {
        buildRelease = release;
        BuildNotes.Visibility = Visibility.Visible;
    }

    // Only a confirmed build can offer the game. Keep setup dialogs, maintenance
    // and the final installation checks in the foreground.
    bool CanPlay(int stage) => buildRelease != null && stage is >= 2 and <= 5 &&
        operation is { IsCancellationRequested: false } && prompt == null;

    void UpdateGameOffer(int stage)
    {
        bool offer = CanPlay(stage);
        if (!offer && Playing) LeaveGame();
        if (offer != (GameInvite.Visibility == Visibility.Visible))
        {
            GameInvite.Visibility = offer ? Visibility.Visible : Visibility.Collapsed;
            WorkFrame.Height = offer ? 118 : 148;
            PlayLabel.Text = Tr(Game?.Invitation ?? "GamePlay");
        }
        if (Playing) OperationTitle.Text = ProgressInfo.StageName(stage);
    }

    void PlayGame(object sender, RoutedEventArgs e)
    {
        if (!ProgressPage.IsVisible || !CanPlay(last.Stage)) return;
        var game = Game;
        if (game == null)
        {
            game = new Arcade { ExitRequested = LeaveGame };
            GameHost.Content = game;
        }
        ProgressDetails.Visibility = Visibility.Collapsed;
        GameHost.Visibility = Visibility.Visible;
        OperationTitle.Text = ProgressInfo.StageName(last.Stage);
        game.Open();
    }

    void LeaveGame()
    {
        if (!Playing) return;
        Game?.Suspend();
        GameHost.Visibility = Visibility.Collapsed;
        ProgressDetails.Visibility = Visibility.Visible;
        OperationTitle.Text = operationCaption;
        PlayLabel.Text = Tr(Game?.Invitation ?? "GamePlay");
        if (GameInvite.IsVisible) GameInvite.Focus();
    }

    void EndGame()
    {
        LeaveGame();
        GameHost.Content = null;
        GameInvite.Visibility = Visibility.Collapsed;
        WorkFrame.Height = 148;
    }
}
