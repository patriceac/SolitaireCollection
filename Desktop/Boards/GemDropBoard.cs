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
    private readonly int Left, Top, W, H;
    private readonly Rect Launcher;
    private readonly Point Muzzle;
    private readonly DrawingGroup table;
    private static readonly Brush Panel = Fade("#1B396E", "#0A1B41"), Night = Ink("#090D28"),
        Gold = Ink("#FFDD59"), Aqua = Ink("#4CF8BC");
    private static readonly Pen Rim = new(Ink("#659ADA"), 2.4);
    private static readonly Typeface Font = new(new FontFamily("Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    private static readonly DrawingGroup Broken = Stone(false), Reinforced = Stone(true),
        Flame = MakeFlame(), Log = MakeLog();
    private static readonly Geometry Arrows = Geometry.Parse("M-27,0 H27 M-15,-12 L-27,0 -15,12 M15,-12 L27,0 15,12");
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
        (Game.IsClassic ? T("Break the logs", "Brise les bûches", "Rompe los troncos") :
            T("Clearing Blocks", "Briser les blocs", "Romper bloques")) +
        (Game.LevelCount == 1 ? "" : $"  ·  {Game.Level}/{Game.LevelCount}");

    public GemDropBoard(Session session, Words words) : base(session, words)
    {
        (Left, Top, W, H) = Game.IsClassic ? (675, 16, 53, 52) : (253, 34, 84, 79);
        Launcher = Game.IsClassic ? new(334, 550, 302, 171) : new(1072, 542, 387, 131);
        Muzzle = Game.IsClassic ? new(485, 658) : new(1156, 609);
        table = MakeTable();
        timer.Tick += (_, _) =>
        {
            if (clock.ElapsedMilliseconds >= (effect?.Shot == true ? 515 : 385)) Stop();
            Animate();
        };
    }

    private static LinearGradientBrush Fade(string from, string to, double angle = 90) =>
        new(ColorOf(from), ColorOf(to), angle);

    private Point Center(int i) => new(Left + (i % Game.Columns + .5) * W, Top + (i / Game.Columns + .5) * H);
    private Rect Tile(int i) => new(Left + i % Game.Columns * W + 1.5, Top + i / Game.Columns * H + 1.5, W - 3, H - 3);

    private DrawingGroup MakeTable()
    {
        var image = new DrawingGroup();
        using (var d = image.Open())
        {
            if (Game.IsClassic)
                d.DrawRoundedRectangle(Ink("#E61B102C"), new Pen(Ink("#B689CE"), 3),
                    new Rect(Left - 8, Top - 8, W * Game.Columns + 16, H * Game.Rows + 16), 18, 18);
            else
            {
                d.DrawRoundedRectangle(Ink("#081A38"), null, new Rect(242, 28, 778, 731), 29, 29);
                d.DrawRoundedRectangle(Fade("#7276BA", "#323770"), new Pen(Ink("#9B9FED"), 2.5),
                    new Rect(244, 24, 774, 730), 26, 26);
                d.DrawRoundedRectangle(Night, new Pen(Ink("#222050"), 3), new Rect(251, 31, 760, 716), 20, 20);
            }
            var one = Game.IsClassic ? Fade("#2C1745", "#442955") : Fade("#111126", "#232345");
            var two = Game.IsClassic ? Fade("#201332", "#381D4C") : Fade("#161535", "#2B2848");
            for (int i = 0; i < Game.Grid.Count; i++)
                d.DrawRoundedRectangle((i & 1) == 0 ? one : two, null, Tile(i), 9, 9);
        }
        image.Freeze();
        return image;
    }

    private static DrawingGroup MakeLog()
    {
        var image = new DrawingGroup();
        using (var d = image.Open())
        {
            d.DrawRoundedRectangle(Fade("#B55829", "#56210E"), new Pen(Ink("#351209"), 3),
                new Rect(-38, -35, 76, 73), 21, 21);
            d.DrawEllipse(Fade("#FFD68B", "#BB642E"), new Pen(Ink("#76330D"), 5), new Point(0, -3), 34, 32);
            foreach (int r in new[] { 10, 18, 26 })
                d.DrawEllipse(null, new Pen(Ink("#B28F421B"), 2.5), new Point(1, -3), r, r - 2);
            d.DrawGeometry(Ink("#733314"), null, Geometry.Parse("M-29,-22 L-8,-10 -25,-26Z M29,18 L14,6 23,23Z"));
            d.DrawGeometry(null, new Pen(Ink("#FFDEA1"), 3), Geometry.Parse("M-29,-10 Q-22,-34 8,-31"));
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

    private static readonly DrawingGroup[] Crystals =
    [
        Crystal("#70FCFF", "#00CFF4", "#0253A2", "M-35,-14 L-15,-35 15,-35 35,-14 35,14 15,35 -15,35 -35,14Z"),
        Crystal("#FF9DEA", "#F629BC", "#90027C", "M0,-40 L39,0 0,40 -39,0Z"),
        Crystal("#FFF497", "#FFB511", "#A44002", "M-25,-32 L25,-32 32,-25 32,25 25,32 -25,32 -32,25 -32,-25Z"),
        Crystal("#A7FF9B", "#27DC67", "#007147", "M0,-39 L33,-20 33,20 0,39 -33,20 -33,-20Z")
    ];

    private static DrawingGroup Crystal(string light, string body, string dark, string outline)
    {
        var image = new DrawingGroup();
        var shape = Geometry.Parse(outline);
        using (var d = image.Open())
        {
            d.DrawGeometry(Fade(light, dark, 68), new Pen(Ink(light), 2), shape);
            d.PushClip(shape);
            d.DrawGeometry(Ink(dark), null, Geometry.Parse("M-40,25 L0,-4 37,-28 27,26 -38,-23Z"));
            d.DrawGeometry(Ink(body), null, Geometry.Parse("M-38,0 L0,-33 36,3 0,31Z"));
            d.PushTransform(new ScaleTransform(.64, .64));
            d.DrawGeometry(Fade(light, body, 50), new Pen(Ink(light), 1.5), shape);
            d.Pop();
            d.DrawGeometry(Ink("#85FFFFFF"), null, Geometry.Parse("M-38,-25 L27,-35 -23,3Z"));
            d.Pop();
            d.DrawGeometry(Brushes.White, null, Geometry.Parse("M-18,-31 L-16,-23 -9,-21 -16,-19 -18,-11 -20,-19 -27,-21 -20,-23Z"));
        }
        image.Freeze();
        return image;
    }

    private void DrawCell(DrawingContext d, Cell cell, Point at, double scale = 1)
    {
        if (Game.IsClassic) scale *= .61;
        else if (cell.Armor == 0) JewelBoard.Gem(d, cell.Color, at, scale * .93);
        d.PushTransform(new MatrixTransform(scale, 0, 0, scale, at.X, at.Y));
        if (cell.Armor > 0)
        {
            d.DrawDrawing(Game.IsClassic ? Log : cell.Armor == 1 ? Broken : Reinforced);
            if (Game.IsClassic && cell.Armor > 1)
            {
                d.DrawEllipse(Ink("#C8441C0D"), null, new Point(0, -2), 23, 23);
                TextAt(d, cell.Armor.ToString(), -11, -2, 38);
            }
        }
        else if (Game.IsClassic) d.DrawDrawing(Crystals[cell.Color - 1]);
        if (cell.Special != Power.None)
        {
            d.DrawEllipse(new RadialGradientBrush(ColorOf("#B6FFFFFF"), Colors.Transparent), null, new(), 45, 45);
            if (cell.Special is Power.Row or Power.Column)
            {
                if (cell.Special == Power.Column) d.PushTransform(new RotateTransform(90));
                d.DrawGeometry(null, new Pen(Night, 9), Arrows);
                d.DrawGeometry(null, new Pen(Brushes.White, 5), Arrows);
                if (cell.Special == Power.Column) d.Pop();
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

        bool suggested = Hint is { From: Fireball, To: >= 0 };
        d.PushOpacity(Game.Fireballs == 0 ? .55 : 1);
        d.DrawRoundedRectangle(Aiming ? Fade("#8F451C", "#342243") : Panel,
            suggested || Aiming ? new Pen(Gold, 4) : hover == Game.Grid.Count ? new Pen(Aqua, 3) : Rim, Launcher, 18, 18);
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

    private void ClassicPanel(DrawingContext d)
    {
        var purple = Fade("#EF613480", "#F12F154A");
        var rim = new Pen(Ink("#CCA8F6"), 2);
        void Box(int y, int h) => d.DrawRoundedRectangle(purple, rim, new Rect(334, y, 302, h), 18, 18);
        Box(39, 81);
        TextAt(d, T("Moves left", "Coups restants", "Movimientos"), 354, 80, 26, max: 179);
        TextAt(d, Game.MovesLeft.ToString(), 615, 80, 37, Game.MovesLeft <= 3 ? Gold : Aqua, true, 76);
        Box(135, 81);
        DrawCell(d, new Cell(0, Armor: 1), new Point(380, 175), 1.18);
        TextAt(d, T("Logs", "Bûches", "Troncos"), 425, 175, 27);
        TextAt(d, Game.Blockers.ToString(), 615, 175, 37, Aqua, true);

        void Reward(int y, Cell icon, string label, int amount, int goal)
        {
            Box(y, 137);
            DrawCell(d, icon, new Point(380, y + 42), 1.15);
            TextAt(d, label, 424, y + 44, 26, Gold, max: 194);
            d.DrawRoundedRectangle(Night, null, new Rect(355, y + 89, 154, 19), 9, 9);
            if (amount > 0) d.DrawRoundedRectangle(Fade("#92FFE2", "#10CC83"), null,
                new Rect(357, y + 91, 150.0 * amount / goal, 15), 7, 7);
            TextAt(d, $"{amount} / {goal}", 615, y + 98, 25, Brushes.White, true, 97);
        }
        Reward(231, new Cell(Game.MissionColor), T("+20 moves", "+20 coups", "+20 movimientos"), Game.Collected, Game.MissionGoal);
        Reward(383, new Cell(2, Power.Star), T("+1 fireball", "+1 boule de feu", "+1 bola de fuego"), Game.Activated, SpecialGoal);

        d.DrawRoundedRectangle(Aiming ? Fade("#8F451C", "#342243") : purple,
            Hint is { From: Fireball, To: >= 0 } || Aiming ? new Pen(Gold, 4) :
            hover == Game.Grid.Count ? new Pen(Aqua, 3) : rim, Launcher, 18, 18);
        TextAt(d, T("Fireballs", "Boules de feu", "Bolas de fuego"), 355, 585, 27, max: 182);
        TextAt(d, $"{Game.Fireballs} / {Game.Capacity}", 615, 585, 25, Gold, true);
        for (int i = 0; i < Game.Capacity; i++)
        {
            d.PushTransform(new MatrixTransform(.81, 0, 0, .81, Muzzle.X + (i - 1) * 86, Muzzle.Y));
            d.PushOpacity(i < Game.Fireballs ? 1 : .22);
            d.DrawDrawing(Flame);
            d.Pop();
            d.Pop();
        }
    }

    public override void Draw(DrawingContext d)
    {
        d.DrawDrawing(table);
        if (Game.IsClassic) ClassicPanel(d);
        else PanelInfo(d);
        if (effect is { } fx) { DrawEffect(d, fx); return; }
        for (int i = 0; i < Game.Grid.Count; i++) DrawCell(d, Game.Grid[i], Center(i));
        // An untargeted launcher action would be a regular tap on tile 81 in Classic.
        bool targeting = (uint)hover < Game.Grid.Count;
        Play? move = Aiming && targeting ? new Play(Fireball, hover) : Hint ?? (targeting ? new Play(hover) : null);
        if (move is not Play action || Game.Preview(action) is not Burst preview) return;
        var border = new Pen(Hint != null || Aiming ? Gold : Aqua, Hint != null ? 4 : 2.5);
        var damaged = new Pen(Gold, 3) { DashStyle = DashStyles.Dash };
        var underlay = new Pen(Night, border.Thickness + 2);
        foreach (int cell in preview.Cells)
        {
            d.DrawRoundedRectangle(null, underlay, Tile(cell), 10, 10);
            d.DrawRoundedRectangle(null, action.To < 0 && Game.Grid[cell].Armor > 1 ? damaged : border, Tile(cell), 10, 10);
        }
        if (preview.Created != Power.None && Game.Grid[action.From].Special == Power.None)
            DrawCell(d, Game.Grid[action.From] with { Special = preview.Created }, Center(action.From), 1.08);
    }

    private void DrawEffect(DrawingContext d, Effect fx)
    {
        double ms = clock.Elapsed.TotalMilliseconds - (fx.Shot ? 130 : 0);
        if (ms < 125)
        {
            double t = Math.Max(0, ms / 125);
            for (int i = 0; i < Game.Grid.Count; i++)
            {
                if (!fx.Hit[i] || !fx.Shot && fx.Before[i].Armor > 1)
                {
                    DrawCell(d, fx.Before[i], Center(i));
                    continue;
                }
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
        for (int i = 0; i < Game.Grid.Count; i++)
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
        bool[] hit = new bool[before.Length];
        foreach (int cell in burst.Cells) hit[cell] = true;
        int[] fall = new int[before.Length];
        Array.Fill(fall, -1);
        if (level == Game.Level)
            for (int col = 0; col < Game.Columns; col++)
            {
                int to = before.Length - Game.Columns + col;
                for (int i = to; i >= 0; i -= Game.Columns)
                {
                    if (Game.Grid[i].Armor > 0) { fall[i] = 0; to = i - Game.Columns; continue; }
                    if (hit[i] && (i != action.From || burst.Created == Power.None)) continue;
                    fall[to] = (to - i) / Game.Columns;
                    to -= Game.Columns;
                }
            }
        effect = new(before, hit, fall, action.To >= 0, action.To);
        clock.Restart();
        timer.Start();
        Animate();
    }

    private int Hit(Point p) => Launcher.Contains(p) ? Game.Grid.Count :
        p.X >= Left && p.Y >= Top && p.X < Left + W * Game.Columns && p.Y < Top + H * Game.Rows
            ? (int)((p.Y - Top) / H) * Game.Columns + (int)((p.X - Left) / W) : -1;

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
        if (Hint is not { From: Fireball, To: >= 0 }) Hint = null;
        Refresh();
    }

    public override void Down(Point p)
    {
        if (Busy) return;
        hover = Hit(p);
        if (hover == Game.Grid.Count) ToggleFireball();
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
