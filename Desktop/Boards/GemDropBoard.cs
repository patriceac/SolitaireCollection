using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolitaireCollection.Core;
using static SolitaireCollection.Core.GemDrop;
using static SolitaireCollection.Desktop.UI;

namespace SolitaireCollection.Desktop;

internal sealed class GemDropBoard : Board
{
    private const int Left = 253, Top = 34, W = 84, H = 79;
    private static readonly Rect Launcher = new(1072, 542, 387, 131);
    private static readonly Point Muzzle = new(1156, 609);
    private static readonly Brush Panel = Fade("#1B396E", "#0A1B41"), Night = Ink("#090D28"),
        Gold = Ink("#FFDD59"), Aqua = Ink("#4CF8BC");
    private static readonly Pen Rim = new(Ink("#659ADA"), 2.4);
    private static readonly Typeface Font = new(new FontFamily("Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    private static readonly DrawingGroup Table = MakeTable(), Broken = Stone(false),
        Reinforced = Stone(true), Flame = MakeFlame();
    private static readonly Geometry Stripes = Geometry.Parse("M-21,6 L6,-21 M-14,17 L17,-14 M-4,24 L24,-4");
    private static readonly Geometry Spark = Geometry.Parse("M0,-25 L6,-7 25,0 6,7 0,25 -6,7 -25,0 -6,-7 Z");
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch clock = new();
    private sealed record Effect(Cell[] Before, bool[] Hit, int[] Fall, bool Shot, int Target);
    private Effect? effect;
    private GemDrop Game => (GemDrop)Round;
    private int hover = -1;
    private bool armed;
    private bool Aiming => Game.Fireballs > 0 && (armed || Game.MovesLeft == 0);
    public override bool Busy => effect != null;
    private string T(string en, string fr, string es) => new Translation(en, fr, es).In(Words.Active);
    public override string Status => Aiming ? T("Choose a target", "Choisissez une cible", "Elige un objetivo") :
        T("Clearing Blocks", "Briser les blocs", "Romper bloques") +
        (Game.LevelCount == 1 ? "" : $"  ·  {Game.Level}/{Game.LevelCount}");

    public GemDropBoard(Session session, Words words) : base(session, words)
    {
        timer.Tick += (_, _) =>
        {
            if (clock.ElapsedMilliseconds >= (effect?.Shot == true ? 515 : 385)) Stop();
            Animate();
        };
    }

    private static LinearGradientBrush Fade(string from, string to, double angle = 90) =>
        new(ColorOf(from), ColorOf(to), angle);

    private static Point Center(int i) => new(Left + (i % GemDrop.Size + .5) * W, Top + (i / GemDrop.Size + .5) * H);
    private static Rect Tile(int i) => new(Left + i % GemDrop.Size * W + 1.5, Top + i / GemDrop.Size * H + 1.5, W - 3, H - 3);

    private static DrawingGroup MakeTable()
    {
        var image = new DrawingGroup();
        using (var d = image.Open())
        {
            d.DrawRoundedRectangle(Ink("#081A38"), null, new Rect(242, 28, 778, 731), 29, 29);
            d.DrawRoundedRectangle(Fade("#7276BA", "#323770"), new Pen(Ink("#9B9FED"), 2.5),
                new Rect(244, 24, 774, 730), 26, 26);
            d.DrawRoundedRectangle(Night, new Pen(Ink("#222050"), 3), new Rect(251, 31, 760, 716), 20, 20);
            var one = Fade("#111126", "#232345");
            var two = Fade("#161535", "#2B2848");
            for (int i = 0; i < Fireball; i++)
                d.DrawRoundedRectangle((i & 1) == 0 ? one : two, null, Tile(i), 9, 9);
        }
        image.Freeze();
        return image;
    }

    private static DrawingGroup Stone(bool solid)
    {
        var image = new DrawingGroup();
        using (var d = image.Open())
        {
            d.DrawRoundedRectangle(Ink("#393945"), new Pen(Night, 2), new Rect(-38, -36, 76, 74), 8, 8);
            d.DrawRoundedRectangle(Fade("#C1BECB", "#68697D", 60), new Pen(Ink("#CCCBD8"), 1.5),
                new Rect(-37, -36, 74, 69), 7, 7);
            d.DrawGeometry(Ink("#42F9F9FF"), null, Geometry.Parse("M-35,-32 H32 L-2,-14 -28,10 Z"));
            if (solid)
            {
                d.DrawRoundedRectangle(null, new Pen(Ink("#636474"), 5), new Rect(-29, -28, 58, 53), 5, 5);
                foreach (int x in new[] { -24, 24 })
                foreach (int y in new[] { -23, 21 })
                    d.DrawEllipse(Fade("#FBF9FB", "#64697A"), new Pen(Night, 1), new Point(x, y), 5, 5);
            }
            else
            {
                var cracks = Geometry.Parse("M-32,-35 L-19,-26 -22,-19 -9,-14 0,-4 8,-7 13,-17 22,-23 31,-36 " +
                    "M-35,31 L-25,17 -19,18 -15,8 -9,7 0,-4 9,3 11,12 21,14 32,30 M-37,-5 L-27,0 -19,-4 -9,-14 " +
                    "M13,-17 L9,-25 15,-36 M11,12 L3,26 4,33 M19,14 L26,7 37,9");
                d.PushTransform(new TranslateTransform(1, 2));
                d.DrawGeometry(null, new Pen(Ink("#7DFFFFFF"), 2), cracks);
                d.Pop();
                d.DrawGeometry(null, new Pen(Ink("#393444"), 2.5), cracks);
            }
        }
        image.Freeze();
        return image;
    }

    private static DrawingGroup MakeFlame()
    {
        var image = new DrawingGroup();
        using (var d = image.Open())
        {
            d.DrawEllipse(new RadialGradientBrush(ColorOf("#FFFF8C00"), ColorOf("#00FF7700")), null, new(), 67, 67);
            d.DrawEllipse(Fade("#F57800", "#B62E02"), new Pen(Gold, 4), new(), 38, 38);
            d.DrawGeometry(Fade("#FFE842", "#FF7211"), new Pen(Ink("#FFFF62"), 2),
                Geometry.Parse("M-23,9 Q-24,-13 -4,-20 L8,-34 8,-20 Q25,-30 35,-48 L33,-28 43,-32 Q28,-19 22,3 C18,27 -17,30 -23,9 Z"));
            d.DrawGeometry(Fade("#FFFFFF", "#FFF057"), null,
                Geometry.Parse("M-15,4 Q-14,-5 1,-9 L21,-23 L12,-5 C18,18 -16,22 -15,4 Z"));
        }
        image.Freeze();
        return image;
    }

    private static void DrawCell(DrawingContext d, Cell cell, Point at, double scale = 1)
    {
        if (cell.Armor == 0) JewelBoard.Gem(d, cell.Color, at, scale * .93);
        if (cell.Armor == 0 && cell.Special == Power.None) return;
        d.PushTransform(new MatrixTransform(scale, 0, 0, scale, at.X, at.Y));
        if (cell.Armor > 0) d.DrawDrawing(cell.Armor == 1 ? Broken : Reinforced);
        else
        {
            d.DrawEllipse(new RadialGradientBrush(ColorOf("#B6FFFFFF"), Colors.Transparent), null, new(), 45, 45);
            if (cell.Special is Power.Row or Power.Column)
            {
                if (cell.Special == Power.Row) d.PushTransform(new ScaleTransform(-1, 1));
                d.DrawGeometry(null, new Pen(Night, 7), Stripes);
                d.DrawGeometry(null, new Pen(Brushes.White, 5), Stripes);
                if (cell.Special == Power.Row) d.Pop();
            }
            else if (cell.Special == Power.Bomb)
            {
                d.DrawEllipse(Night, new Pen(Brushes.White, 3), new Point(0, 4), 16, 16);
                d.DrawLine(new Pen(Gold, 5), new Point(7, -10), new Point(15, -23));
                d.DrawEllipse(Brushes.White, null, new Point(15, -23), 5, 5);
            }
            else d.DrawGeometry(Brushes.White, new Pen(Gold, 2), Spark);
        }
        d.Pop();
    }

    private static void TextAt(DrawingContext d, string text, double x, double y, double size,
        Brush? color = null, bool right = false, double max = 350)
    {
        var line = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            Font, size, color ?? Brushes.White, 1);
        if (line.Width > max) line.SetFontSize(size * max / line.Width);
        d.DrawText(line, new Point(right ? x - line.Width : x, y - line.Height * .53));
    }

    private void PanelInfo(DrawingContext d)
    {
        d.DrawRoundedRectangle(Panel, Rim, new Rect(1070, 88, 381, 84), 18, 18);
        TextAt(d, T("Moves left", "Coups restants", "Movimientos"), 1100, 130, 31, max: 243);
        TextAt(d, Game.MovesLeft.ToString(), 1418, 130, 39, Game.MovesLeft <= 3 ? Gold : Aqua, true);
        d.DrawRoundedRectangle(Panel, Rim, new Rect(1070, 196, 382, 92), 18, 18);
        TextAt(d, T("Blockers", "Blocs", "Bloques"), 1100, 242, 31);
        DrawCell(d, new Cell(0, Armor: 1), new Point(1333, 241), .78);
        TextAt(d, Game.Blockers.ToString(), 1418, 242, 38, Aqua, true);

        d.DrawRoundedRectangle(Panel, Rim, new Rect(1071, 313, 387, 202), 18, 18);
        TextAt(d, T("Mission", "Mission", "Misión"), 1100, 355, 33);
        int goal = Game.MissionGoal;
        TextAt(d, T($"Clear {goal} gems", $"Retirer {goal} gemmes", $"Quita {goal} gemas"), 1100, 408, 29, max: 258);
        JewelBoard.Gem(d, Game.MissionColor, new Point(1402, 406), .7);
        d.DrawRoundedRectangle(Ink("#081832"), new Pen(Ink("#466293"), 2), new Rect(1099, 448, 224, 31), 10, 10);
        if (Game.Collected > 0)
            d.DrawRoundedRectangle(Fade("#92FFE2", "#10CC83"), null,
                new Rect(1102, 451, 218.0 * Game.Collected / goal, 25), 8, 8);
        TextAt(d, $"{Game.Collected} / {goal}", 1436, 464, 28, Aqua, true, 104);

        bool suggested = Hint?.From == Fireball;
        d.PushOpacity(Game.Fireballs == 0 ? .55 : 1);
        d.DrawRoundedRectangle(Aiming ? Fade("#8F451C", "#342243") : Panel,
            suggested || Aiming ? new Pen(Gold, 4) : hover == Fireball ? new Pen(Aqua, 3) : Rim, Launcher, 18, 18);
        d.PushTransform(new TranslateTransform(Muzzle.X, Muzzle.Y));
        d.DrawDrawing(Flame);
        d.Pop();
        if (Game.Fireballs != 1)
        {
            d.DrawEllipse(Night, new Pen(Gold, 2), Muzzle + new Vector(31, 23), 18, 18);
            TextAt(d, Game.Fireballs.ToString(), Muzzle.X + 24, Muzzle.Y + 23, 24);
        }
        TextAt(d, T("Fireball", "Boule de feu", "Bola de fuego"), 1244, 610, 35, max: 194);
        d.Pop();
    }

    public override void Draw(DrawingContext d)
    {
        d.DrawDrawing(Table);
        PanelInfo(d);
        if (effect is { } fx) { DrawEffect(d, fx); return; }
        var action = Hint ?? (Aiming ? new Play(Fireball, hover) : new Play(hover));
        Burst? preview = Game.Preview(action);
        for (int i = 0; i < Fireball; i++) DrawCell(d, Game.Grid[i], Center(i));
        if (preview == null) return;
        var border = new Pen(Hint != null || Aiming ? Gold : Aqua, Hint != null ? 4 : 2.5);
        foreach (int cell in preview.Cells) d.DrawRoundedRectangle(null, border, Tile(cell), 10, 10);
    }

    private void DrawEffect(DrawingContext d, Effect fx)
    {
        double ms = clock.Elapsed.TotalMilliseconds - (fx.Shot ? 130 : 0);
        if (ms < 125)
        {
            double t = Math.Max(0, ms / 125);
            for (int i = 0; i < Fireball; i++)
            {
                if (!fx.Hit[i]) { DrawCell(d, fx.Before[i], Center(i)); continue; }
                d.PushOpacity(1 - t);
                DrawCell(d, fx.Before[i], Center(i), 1 - t * t);
                if (t > 0)
                    for (int n = 0; n < 6; n++)
                    {
                        double a = i + n * Math.PI / 3;
                        var p = Center(i) + new Vector(Math.Cos(a), Math.Sin(a)) * (18 + 34 * t);
                        d.DrawEllipse(n % 2 == 0 ? Gold : Brushes.White, null, p, 5, 5);
                    }
                d.Pop();
            }
            if (ms < 0)
            {
                var p = Muzzle + (Center(fx.Target) - Muzzle) * (1 + ms / 130);
                d.PushTransform(new TranslateTransform(p.X, p.Y));
                d.DrawDrawing(Flame);
                d.Pop();
            }
            return;
        }
        double progress = Math.Clamp((ms - 125) / 260, 0, 1);
        double drop = (1 - progress * progress) * H;
        for (int i = 0; i < Fireball; i++)
        {
            // Negative offsets are newly generated gems entering a column segment.
            int rows = fx.Fall[i];
            if (rows < 0) d.PushOpacity(progress);
            DrawCell(d, Game.Grid[i], Center(i) - new Vector(0, rows < 0 ? drop / 2 : rows * drop));
            if (rows < 0) d.Pop();
        }
    }

    private void PlayMove(Play action)
    {
        if (Game.Preview(action) is not Burst burst) return;
        armed = false;
        if (!Animations) { Commit(action); return; }
        var before = Game.Grid.ToArray();
        int level = Game.Level;
        if (!Commit(action)) return;
        bool[] hit = new bool[Fireball];
        foreach (int cell in burst.Cells) hit[cell] = true;
        int[] fall = new int[Fireball];
        Array.Fill(fall, -1);
        if (level == Game.Level)
            for (int col = 0; col < GemDrop.Size; col++)
            {
                int to = Fireball - GemDrop.Size + col;
                for (int i = to; i >= 0; i -= GemDrop.Size)
                {
                    if (Game.Grid[i].Armor > 0) { fall[i] = 0; to = i - GemDrop.Size; continue; }
                    if (hit[i] && (i != action.From || burst.Created == Power.None)) continue;
                    fall[to] = (to - i) / GemDrop.Size;
                    to -= GemDrop.Size;
                }
            }
        effect = new(before, hit, fall, action.From == Fireball, action.To);
        clock.Restart();
        timer.Start();
        Animate();
    }

    private static int Hit(Point p) => Launcher.Contains(p) ? Fireball :
        p.X >= Left && p.Y >= Top && p.X < Left + W * GemDrop.Size && p.Y < Top + H * GemDrop.Size
            ? (int)((p.Y - Top) / H) * GemDrop.Size + (int)((p.X - Left) / W) : -1;

    public override void Move(Point p)
    {
        if (hover == Hit(p)) return;
        hover = Hit(p);
        Animate();
    }

    private void ToggleFireball()
    {
        if (Game.Fireballs == 0) return;
        armed = !armed;
        if (Hint?.From != Fireball) Hint = null;
        Refresh();
    }

    public override void Down(Point p)
    {
        if (Busy) return;
        hover = Hit(p);
        if (hover == Fireball) ToggleFireball();
        else if (hover >= 0) PlayMove(Aiming ? new(Fireball, hover) : new(hover));
        else if (armed) ToggleFireball();
    }

    public override bool KeyDown(Key key)
    {
        if (key != Key.F && !(key == Key.Escape && armed)) return false;
        ToggleFireball();
        return true;
    }

    private void Stop()
    {
        timer.Stop();
        clock.Reset();
        effect = null;
    }

    public override void Cancel()
    {
        Stop();
        armed = false;
        hover = -1;
    }
}
