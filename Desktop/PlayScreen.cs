using SolitaireCollection.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using static SolitaireCollection.Desktop.UI;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed partial class MainWindow
{
    private TextBlock timeText = null!, scoreText = null!, moveText = null!, status = null!;
    private Button undoButton = null!, redoButton = null!, hintButton = null!;
    private Button? undoAllButton;
    private readonly List<Button> extras = [];
    private static readonly Brush GreenBand = Ink("#084631");
    private bool PlayingCards => game?.Kind <= GameKind.TriPeaks;
    private Brush TableBand => PlayingCards ? GreenBand : Navy;

    private void Enter(Session next)
    {
        Dismiss();
        board?.Cancel();
        if (game != next) game?.Pause();
        game = next;
        ExtendBackground();
        finished = false;
        dirty = true;
        scene.Children.Clear();
        Title = words.Title(game.Kind) + " · Solitaire Collection";
        Background = Art.Table(game.Kind);
        scene.Background = null;
        var divider = PlayingCards ? Ink("#2B8F6B") : Line;
        scene.Put(Box(TableBand, WidthUnits, 78), 0, 0);
        scene.Put(Box(divider, WidthUnits, 1), 0, 78);
        scene.Put(IconButton(words[Label.Home], "\uE80F", Home), 18, 10);
        var heading = Row(Text(words.Title(game.Kind), 33, bold: true));
        if (game.Daily.HasValue)
        {
            var calendar = Glyph("\uE787", 24, Mint);
            calendar.Margin = new Thickness(14, 0, 0, 0);
            heading.Children.Add(calendar);
        }
        scene.Put(heading, 91, 15);
        heading.Measure(new Size(580, 76));
        var info = new StackPanel();
        if (Session.Options(game.Kind) > 1)
            info.Children.Add(Text(words.Option(game.Kind, game.Option), 20, Mint));
        info.Children.Add(status = Text("", 21, Pale));
        double left = heading.DesiredSize.Width + 129;
        var statusPanel = Fit(info, 810 - left, 69);
        statusPanel.HorizontalAlignment = HorizontalAlignment.Left;
        statusPanel.MaxWidth = 810 - left;
        statusPanel.Width = double.NaN;
        scene.Put(statusPanel, left, 4);

        TextBlock Meter(Label label, int x)
        {
            var stack = new StackPanel { Width = 194 };
            var caption = Text(words[label], 18, Pale);
            var number = Text("0", 29, bold: true);
            caption.TextAlignment = number.TextAlignment = TextAlignment.Center;
            stack.Children.Add(caption);
            stack.Children.Add(number);
            scene.Put(stack, x, 6);
            return number;
        }
        scoreText = Meter(Label.Score, 835);
        moveText = Meter(Label.Moves, 1030);
        timeText = Meter(Label.Time, 1225);
        scene.Put(Box(divider, 1, 44), 1446, 17);
        scene.Put(IconButton(words[Label.Pause], "\uE769", Pause), 1461, 10);
        scene.Put(IconButton(words[Label.HowTo], "\uE897", () => Help(game.Kind)), 1527, 10);
        scene.Put(IconButton(words[Label.Settings], "\uE713", Options), 1593, 10);

        board = game.Kind switch
        {
            GameKind.Klondike or GameKind.FreeCell or GameKind.Spider => new ColumnsBoard(game, words),
            GameKind.Pyramid or GameKind.TriPeaks => new PeaksBoard(game, words),
            GameKind.Jigsaw => new JigsawBoard(game, words),
            GameKind.Mahjong => new MahjongBoard(game, words),
            GameKind.Sudoku => new SudokuBoard(game, words),
            GameKind.Bubble => new BubbleBoard(game, words),
            GameKind.GravityBlocks => new BlocksBoard(game, words),
            GameKind.Jewel => new JewelBoard(game, words),
            GameKind.GemDrop => new GemDropBoard(game, words),
            GameKind.Mahjong3D => new Mahjong3DBoard(game, words),
            GameKind.WordGames => new WordGamesBoard(game, words),
            GameKind.Minesweeper => new MinesweeperBoard(game, words),
            _ => throw new InvalidOperationException()
        };
        board.Animations = Settings.Animations;
        board.SingleClick = Settings.SingleClick;
        board.Changed = Changed;
        surface = new Surface(board, () => lastInput = Environment.TickCount64);
        scene.Put(surface, 36, 84);
        scene.Put(Box(TableBand, WidthUnits, 90), 0, 851);
        scene.Put(Box(divider, WidthUnits, 1), 0, 850);
        Panel tools = PlayingCards ? new UniformGrid { Rows = 1, Width = 1600, Height = 84 } : Row();
        Button Add(Label label, string icon, Action click, bool primary = false)
        {
            void Run()
            {
                click();
                if (overlay == null) surface?.Focus();
            }
            Button b;
            if (PlayingCards)
            {
                var column = new StackPanel();
                var mark = Glyph(icon, 31, label switch
                {
                    Label.NewGame => Ink("#70CEFF"),
                    Label.Hint or Label.Solver => Ink("#FFE580"),
                    Label.Undo or Label.UndoAll => Ink("#FFB182"),
                    _ => Brushes.White
                });
                mark.HorizontalAlignment = HorizontalAlignment.Center;
                mark.Margin = new Thickness(0, 0, 0, 4);
                column.Children.Add(mark);
                column.Children.Add(Text(words[label], 21));
                b = Button(words[label], Run, Fit(column, 179, 73), 80);
            }
            else b = ActionButton(words[label], Run, icon, primary);
            b.Margin = new Thickness(7, 0, 7, 0);
            tools.Children.Add(b);
            return b;
        }
        Add(Label.NewGame, "\uE710", () => Choose(game.Kind, true), true).ToolTip = "F2";
        Add(Label.Restart, "\uE72C", Restart);
        if (PlayingCards) Add(Label.Solver, "\uE8D7", Solve);
        hintButton = Add(Label.Hint, "\uEA80", ShowHint);
        hintButton.ToolTip = game.Kind == GameKind.WordGames ? "Ctrl+H" : "H";
        undoAllButton = PlayingCards ? Add(Label.UndoAll, "\uE892", () =>
        {
            board.Cancel();
            Touch();
            game.UndoAll();
            dirty = true;
            finished = false;
            Changed(false);
        }) : null;
        undoButton = Add(Label.Undo, "\uE7A7", () => Undo(false));
        undoButton.ToolTip = "Ctrl+Z";
        redoButton = Add(Label.Redo, "\uE7A6", () => Undo(true));
        redoButton.ToolTip = "Ctrl+Y";
        extras.Clear();
        foreach (var t in board.Tools)
        {
            string glyph = t.Label switch
            {
                Label.Preview => "\uE890", Label.Shuffle => "\uE8B1",
                Label.Gravity => "\uE74B", Label.Edges => "\uE739", _ => "\uE73E"
            };
            extras.Add(Add(t.Label, glyph, () =>
            {
                Touch();
                t.Run();
                Changed(false);
            }));
        }
        var footer = new Grid { Width = 1612, Height = 88 };
        footer.Children.Add(new Viewbox { Child = tools, StretchDirection = StretchDirection.DownOnly });
        scene.Put(footer, 30, 852);
        Touch();
        Changed(false);
        game.Resume();
        surface.Focus();
    }

    private void Changed(bool played)
    {
        if (game == null || board == null || surface == null) return;
        if (played)
        {
            Touch();
            dirty = true;
            finished = false;
            if (Settings.Sound && !game.Round.IsWon) Sounds.Move(game.Kind);
        }
        moveText.Text = game.Moves.ToString("N0");
        scoreText.Text = game.Round.Score.ToString("N0");
        timeText.Text = FormatTime(game.DisplaySeconds);
        status.Text = board.Status;
        undoButton.IsEnabled = game.CanUndo;
        if (undoAllButton != null) undoAllButton.IsEnabled = game.CanUndo;
        redoButton.IsEnabled = game.CanRedo;
        hintButton.IsEnabled = !game.Round.IsWon && !game.Round.IsLost;
        int i = 0;
        foreach (var item in board.Tools)
        {
            extras[i].IsEnabled = item.Enabled;
            extras[i].Background = item.Active ? Tint : PlayingCards ? Brushes.Transparent : Field;
            extras[i++].BorderBrush = item.Active ? Mint : PlayingCards ? Brushes.Transparent : Line;
        }
        surface.InvalidateVisual();
    }

    private void ShowHint()
    {
        if (board == null || game == null || board.Busy) return;
        board.Hint = game.Round.Hint();
        hintAt = lastInput = Environment.TickCount64;
        Changed(false);
        if (board.Hint == null) status.Text = words[Label.NoHint];
    }

    private void Solve()
    {
        if (board == null || game == null || board.Busy) return;
        int? steps = game.SolutionLength();
        board.Hint = steps.HasValue ? game.Round.Hint() : null;
        hintAt = lastInput = Environment.TickCount64;
        Changed(false);
        status.Text = steps.HasValue ? string.Format(words[Label.SolvedIn], steps.Value) : words[Label.NoLine];
    }

    private void Undo(bool redo)
    {
        if (board == null || game == null) return;
        board.Cancel();
        Touch();
        if (redo ? game.Redo() : game.Undo()) dirty = true;
        finished = false;
        Changed(false);
    }

    private void Restart()
    {
        if (game == null) return;
        var current = game;
        void DoRestart()
        {
            current.Restart();
            Enter(current);
        }
        if (game.Moves == 0 || game.Round.IsWon || game.Round.IsLost) DoRestart();
        else Confirm(words[Label.Restart], DoRestart);
    }
}
