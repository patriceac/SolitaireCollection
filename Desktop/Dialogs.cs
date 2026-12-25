using SolitaireCollection.Core;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using static SolitaireCollection.Desktop.UI;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed partial class MainWindow
{
    private StackPanel Dialog(string title, double width = 620, Action? back = null)
    {
        game?.Pause();
        board?.Cancel();
        surface?.InvalidateVisual();
        if (overlay != null) stage.Children.Remove(overlay);
        scene.IsEnabled = false;
        // IsHitTestVisible keeps the underlying board fully colored below the scrim.
        scene.IsHitTestVisible = false;
        overlay = new Grid { Background = Ink("#AF010D23"), Focusable = true };
        KeyboardNavigation.SetTabNavigation(overlay, KeyboardNavigationMode.Cycle);
        stage.Children.Add(overlay);
        ExtendBackground();
        escape = back ?? Dismiss;
        var close = IconButton(words[Label.Close], "\uE711", escape);
        var header = new Grid { Height = 64 };
        header.Children.Add(Text(title, 35, bold: true));
        close.HorizontalAlignment = HorizontalAlignment.Right;
        header.Children.Add(close);
        var stack = new StackPanel { Width = width };
        stack.Children.Add(header);
        var divider = Box(Line, width, 1);
        divider.Margin = new Thickness(0, 10, 0, 15);
        stack.Children.Add(divider);
        var panel = new Border
        {
            Child = stack, Padding = new Thickness(34, 18, 34, 30),
            BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(19),
            BorderBrush = Ink("#6095BF"), Background = new LinearGradientBrush(ColorOf("#103A6E"), ColorOf("#08254A"), 85),
            Effect = new DropShadowEffect { BlurRadius = 49, Color = Colors.Black, Opacity = .50, ShadowDepth = 9 }
        };
        var scale = new Viewbox { Child = panel, StretchDirection = StretchDirection.DownOnly,
            Margin = new Thickness(40, 30, 40, 30), HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        overlay.Children.Add(scale);
        if (Settings.Animations) panel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(115)));
        overlay.Focus();
        return stack;
    }

    private void Dismiss()
    {
        if (overlay == null) return;
        stage.Children.Remove(overlay);
        overlay = null;
        ExtendBackground();
        escape = null;
        scene.IsEnabled = true;
        scene.IsHitTestVisible = true;
        surface?.Focus();
        game?.Resume();
        Touch();
        Changed(false);
    }

    private static void Caption(StackPanel panel, string text, double size = 23)
    {
        var line = Text(text, size, Pale);
        line.TextWrapping = TextWrapping.Wrap;
        line.FontWeight = FontWeights.Normal;
        line.Margin = new Thickness(1, 7, 1, 11);
        panel.Children.Add(line);
    }

    private static Button Choice(StackPanel panel, string name, Action action, bool primary = false, string icon = "")
    {
        var button = ActionButton(name, action, icon, primary);
        button.Margin = new Thickness(0, 6, 0, 6);
        panel.Children.Add(button);
        return button;
    }

    private void Choose(GameKind kind, bool fromGame = false)
    {
        if (game != null) library.Keep(game);
        var normal = library.Pending(kind);
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var daily = library.Pending(kind, today);
        var dialog = Dialog(words.Title(kind));
        if (!fromGame && normal != null)
        {
            string label = $"{words[Label.Resume]}  ·  {words.Option(kind, normal.Option)}  ·  {FormatTime(normal.Seconds)}";
            Choice(dialog, label, () => Enter(Session.Restore(normal)), true, "\uE768");
        }
        Caption(dialog, words[Label.NewGame] + (Session.Options(kind) > 1 ? "  ·  " + words[Label.SelectMode] : ""));
        if (kind <= GameKind.TriPeaks)
        {
            var deal = Row();
            void PickDeal(bool winnable)
            {
                dirty |= Settings.WinnableDeals != winnable;
                Settings.WinnableDeals = winnable;
                foreach (Button b in deal.Children)
                {
                    bool selected = (b == deal.Children[0]) == winnable;
                    b.Background = selected ? Tint : Field;
                    b.BorderBrush = selected ? Mint : Line;
                }
            }
            foreach (var label in new[] { Label.Winnable, Label.RandomDeal })
            {
                var b = ActionButton(words[label], () => PickDeal(label == Label.Winnable));
                b.Width = 304;
                if (deal.Children.Count > 0) b.Margin = new Thickness(12, 0, 0, 0);
                deal.Children.Add(b);
            }
            PickDeal(Settings.WinnableDeals);
            dialog.Children.Add(deal);
        }
        int? picture = null;
        if (kind == GameKind.Jigsaw)
        {
            var strip = Row();
            var previews = new List<Button>();
            void Select(int id)
            {
                picture = id;
                for (int j = 0; j < previews.Count; j++)
                    previews[j].BorderBrush = j == id ? Mint : Brushes.Transparent;
            }
            for (int id = 0; id < 4; id++)
            {
                int index = id;
                var sample = new Image { Source = Art.Puzzle(id), Width = 138, Height = 92 };
                var tile = Button($"{words[Label.Preview]} {id + 1}", () => Select(index), sample, 106, 155);
                tile.BorderThickness = new Thickness(3);
                previews.Add(tile);
                strip.Children.Add(tile);
            }
            dialog.Children.Add(strip);
            Select(Random.Shared.Next(4));
        }
        // Keep the original mode numbers stable for saved games.
        int first = kind is GameKind.Mahjong or GameKind.Bubble or GameKind.Jewel or GameKind.GravityBlocks or GameKind.Jigsaw
            or GameKind.GemDrop or GameKind.Mahjong3D or GameKind.Minesweeper ? 3 : 0;
        int last = Settings.LastMode.GetValueOrDefault(kind, first);
        for (int i = 0; i < Session.Options(kind); i++)
        {
            int mode = kind == GameKind.Sudoku ? (i switch { < 3 => i, 6 => 3, _ => i + 1 })
                                               : (first + i) % Session.Options(kind);
            void Begin()
            {
                void Start() => Enter(library.New(kind, mode, picture: picture));
                if (normal != null) Confirm(words[Label.NewGame], Start, () => Choose(kind, fromGame));
                else Start();
            }
            Choice(dialog, words.Option(kind, mode), Begin, mode == last && (normal == null || fromGame));
        }
        bool done = library.Stats(kind).LastDaily == today;
        string caption = done ? words[Label.WonToday] :
            words[Label.Daily] + "  ·  " + (daily != null ? words[Label.Resume] : today.ToString("d"));
        Choice(dialog, caption, () => Enter(daily != null ? Session.Restore(daily) : library.New(kind, 0, today)),
            false, done ? "\uE73E" : "\uE787").IsEnabled = !done;
        var help = Button(words[Label.HowTo], () => Help(kind, () => Choose(kind, fromGame)), Text(words[Label.HowTo], 22, Pale), 48);
        dialog.Children.Add(help);
    }

    private void Languages()
    {
        var panel = Dialog(words[Label.Language], 535);
        foreach (var lang in Enum.GetValues<Language>())
        {
            bool active = Settings.Language == lang;
            Choice(panel, words.LanguageName(lang), () =>
            {
                Settings.Language = lang;
                words = library.Words;
                dirty = true;
                Flush();
                if (game != null) Enter(game);
                else Home();
            }, active, active ? "\uE73E" : "");
        }
    }

    private void Options()
    {
        var panel = Dialog(words[Label.Settings], 670);
        Choice(panel, words[Label.Language] + "  ·  " + words.LanguageName(Settings.Language), Languages, false, "\uE774");
        void Toggle(Label label, Func<bool> read, Action<bool> set)
        {
            var grid = new Grid { Width = panel.Width - 36 };
            grid.Children.Add(Text(words[label]));
            var knob = Box(Brushes.White, 24, 24, 12);
            knob.Margin = new Thickness(5, 0, 5, 0);
            var track = Box(Field, 63, 34, 17);
            track.HorizontalAlignment = HorizontalAlignment.Right;
            track.Child = knob;
            grid.Children.Add(track);
            var button = Button(words[label], () =>
            {
                set(!read());
                dirty = true;
                if (board != null) { board.Animations = Settings.Animations; board.SingleClick = Settings.SingleClick; }
                Update();
            }, grid, 68);
            void Update()
            {
                track.Background = read() ? Mint : Ink("#587395");
                knob.HorizontalAlignment = read() ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                knob.Background = read() ? Navy : Brushes.White;
            }
            Update();
            panel.Children.Add(button);
        }
        Toggle(Label.SingleClick, () => Settings.SingleClick, v => Settings.SingleClick = v);
        Toggle(Label.AutomaticHints, () => Settings.AutomaticHints, v => Settings.AutomaticHints = v);
        Toggle(Label.Animation, () => Settings.Animations, v => Settings.Animations = v);
        Toggle(Label.Sound, () => Settings.Sound, v => Settings.Sound = v);
        Choice(panel, words[WindowStyle == WindowStyle.None ? Label.ExitFullScreen : Label.FullScreen] + "  ·  F11",
            () => { Fullscreen(); Dismiss(); }, false, "\uE740");
        Choice(panel, words[Label.Close], Dismiss, true);
    }

    private void Statistics()
    {
        var stats = Dialog(words[Label.Statistics], 1320);
        int[] widths = [242, 180, 176, 176, 190, 166, 190];
        void LineOfStats(bool top, params string[] values)
        {
            var line = Row();
            for (int i = 0; i < values.Length; i++)
            {
                var cell = new Grid { Width = widths[i], Height = 52 };
                var name = Text(values[i], top ? 20 : 23, top ? Pale : i == 0 ? Mint : Brushes.White, !top && i == 0);
                name.HorizontalAlignment = i == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center;
                var fit = new Viewbox { Child = name, MaxWidth = widths[i] - 12, StretchDirection = StretchDirection.DownOnly,
                    HorizontalAlignment = name.HorizontalAlignment };
                cell.Children.Add(fit);
                line.Children.Add(cell);
            }
            stats.Children.Add(line);
            stats.Children.Add(Box(Ink("#354F78"), 1320, 1));
        }
        LineOfStats(true, "", words[Label.Played], words[Label.Won], words[Label.WinRate], words[Label.BestScore],
            words[Label.BestTime], words[Label.BestStreak]);
        foreach (var kind in Enum.GetValues<GameKind>())
        {
            var r = library.Stats(kind);
            bool endless = kind == GameKind.GravityBlocks && r.Wins == 0;
            LineOfStats(false, words.Title(kind), r.Games.ToString("N0"), endless ? "—" : r.Wins.ToString("N0"),
                r.Games == 0 || endless ? "—" : ((double)r.Wins / r.Games).ToString("P0"),
                r.Games == 0 ? "—" : r.BestScore.ToString("N0"), r.BestTime == null ? "—" : FormatTime(r.BestTime.Value),
                endless ? "—" : r.BestStreak.ToString("N0"));
        }
    }

    private void Help(GameKind kind, Action? back = null)
    {
        var dialog = Dialog(words.Title(kind) + "  ·  " + words[Label.HowTo], 800, back);
        Caption(dialog, words.Rules(kind), 26);
        Choice(dialog, words[back == null ? Label.Close : Label.Back], back ?? Dismiss, true);
    }

    private void Pause()
    {
        var dialog = Dialog(words[Label.Paused], 535);
        Choice(dialog, words[Label.Resume], Dismiss, true, "\uE768");
        Choice(dialog, words[Label.Home], Home, false, "\uE80F");
    }

    private void Message(string title, string name, Action action) =>
        Choice(Dialog(title), name, action, true);

    private void Confirm(string name, Action action, Action? back = null)
    {
        var panel = Dialog(words[Label.Abandon], 700, back);
        Choice(panel, words[Label.Cancel], back ?? Dismiss);
        Choice(panel, name, action, true);
    }

    private void GameOver()
    {
        var current = game!;
        bool win = current.Round.IsWon;
        void End()
        {
            library.Keep(current, true);
            dirty = true;
            Flush();
        }
        void Leave() { End(); Home(); }
        if (win)
        {
            End();
            if (Settings.Sound) Sounds.Win();
        }
        var loss = current.Kind switch
        {
            GameKind.Minesweeper => Label.MineHit,
            GameKind.Mahjong3D => Label.TimeUp,
            _ => Label.NoMoves
        };
        var panel = Dialog(words[win ? Label.Victory : loss], 620, Leave);
        if (win)
        {
            var trophy = Glyph("\uECA7", 80, Ink("#FFDD74"));
            trophy.HorizontalAlignment = HorizontalAlignment.Center;
            trophy.Margin = new Thickness(0, 10, 0, 10);
            panel.Children.Add(trophy);
            if (Settings.Animations) Celebrate();
        }
        var line = Text($"{words[Label.Score]}  {current.Round.Score:N0}     {words[Label.Time]}  {FormatTime(current.Seconds)}     {words[Label.Moves]}  {current.Moves}", 23, Pale);
        panel.Children.Add(Fit(line, 615, 64));
        if (!win && current.CanUndo && current.Kind != GameKind.Mahjong3D)
            Choice(panel, words[Label.Undo], () => { Dismiss(); Undo(false); }, true, "\uE7A7");
        if (current.Daily.HasValue)
        {
            // A daily challenge must never replace a separate, unfinished casual game.
            if (win) Choice(panel, words[Label.NewGame], () => { Leave(); Choose(current.Kind); }, true);
            else Choice(panel, words[Label.Restart], () => { End(); Restart(); });
        }
        else
        {
            Choice(panel, words[Label.PlayAgain], () => { End(); Enter(library.New(current.Kind, current.Option)); }, win);
            if (!win) Choice(panel, words[Label.Restart], () => { End(); Restart(); });
        }
        Choice(panel, words[Label.Home], Leave, false, "\uE80F");
    }

    private void Celebrate()
    {
        var canvas = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
        overlay!.Children.Insert(0, canvas);
        Brush[] colors = [Mint, Brushes.Gold, Brushes.DeepSkyBlue, Brushes.Coral, Brushes.White];
        for (int i = 0; i < 80; i++)
        {
            var flake = Box(colors[i % colors.Length], 9, 17, 2);
            var spin = new RotateTransform(0, 5, 8);
            flake.RenderTransform = spin;
            canvas.Put(flake, Random.Shared.Next(1672), -20);
            var duration = TimeSpan.FromMilliseconds(Random.Shared.Next(1900, 3400));
            var fall = new DoubleAnimation(-20, 980, duration)
            {
                BeginTime = TimeSpan.FromMilliseconds(Random.Shared.Next(850)), AccelerationRatio = .54
            };
            spin.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 720, duration));
            flake.BeginAnimation(Canvas.TopProperty, fall);
        }
    }
}
