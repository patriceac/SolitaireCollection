using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolitaireCollection.Core;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed class JewelBoard : Board
{
    private const int Edge = Jewel.Size, Bank = Jewel.Bank, Step = 89, Left = 232, Top = 24;
    private const int ClassicOffset = 360, WaveTime = 290;
    private static readonly Rect[] Cells = Enumerable.Range(0, Bank)
        .Select(i => new Rect(Left + i % Edge * Step + 2, Top + i / Edge * Step + 2, Step - 4, Step - 4)).ToArray();
    private static readonly Brush Mint = Paint(0x66FFBC), Sky = Paint(0x85DDFF), Gold = Paint(0xFFDE61),
        Pale = Paint(0xCFDDFD), Dim = Paint(0x8498C4), Ink = Paint(0x090E31);
    private static readonly Brush Panel = Blend(0x173570, 0x101944), Slot = Blend(0x0C1336, 0x20285A);
    private static readonly Pen PanelRim = new(Paint(0x5173B6), 2);
    private static readonly Typeface Font = new(new FontFamily("Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    private static readonly DrawingGroup Table = MakeTable(false), ClassicTable = MakeTable(true);
    private static readonly Brush Purple = Blend(0x371D60, 0x170F37);
    private static readonly Pen Violet = new(Paint(0xAE80F4), 2);
    private readonly Rect[] reserve;
    private readonly double panelY;
    private Jewel Game => (Jewel)Round;
    private int selected = -1, pressed = -1, hover = -1;
    private bool dragging;
    private Point anchor;

    private sealed record Effect(Play Move, int[] Swapped, int Replaced, int Cleared, int Award, Point Start);
    private Effect? effect;
    private readonly Stopwatch elapsed = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    public override bool Busy => effect != null && (Game.IsClassic || Game.IsWon || elapsed.ElapsedMilliseconds < 120);

    public JewelBoard(Session session, Words words) : base(session, words)
    {
        int count = Game.Bonuses.Count;
        panelY = (760 - (226 + 111 * ((count + 1) / 2))) / 2.0;
        reserve = Game.IsClassic ? Enumerable.Range(0, Jewel.Capacity).Select(i => new Rect(
            302 + i % 3 * 80, 430 + i / 3 * 80, 72, 72)).ToArray() : Enumerable.Range(0, count).Select(i => new Rect(
            1026 + (count % 2 == 1 && i == count - 1 ? 87 : i % 2 * 174), panelY + 220 + i / 2 * 111,
            162, 99)).ToArray();
        timer.Tick += (_, _) =>
        {
            if (elapsed.ElapsedMilliseconds >= (Game.IsClassic ? 120 + Game.Waves.Count * WaveTime : 440)) StopEffect();
            Animate();
        };
    }

    private static SolidColorBrush Paint(uint rgb) =>
        new(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
    private static LinearGradientBrush Blend(uint a, uint b, double angle = 90) =>
        new(Paint(a).Color, Paint(b).Color, angle);
    private static Point Center(Rect r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    private int Offset => Game.IsClassic ? ClassicOffset : 0;
    private Rect Cell(int i) => Rect.Offset(Cells[i], Offset, 0);
    private Point Position(int id) => id < Bank ? Center(Cell(id)) :
        Game.IsClassic ? Center(reserve[Game.Bonuses.Take(id - Bank).Sum()]) : Center(reserve[id - Bank]) - new Vector(34, 0);

    // The classic tray shows each earned jewel separately. Moves still identify it by color.
    private int ReserveId(int slot)
    {
        if (!Game.IsClassic) return Bank + slot;
        for (int color = 0; color < Game.Bonuses.Count; color++)
            if ((slot -= Game.Bonuses[color]) < 0) return Bank + color;
        return -1;
    }

    private static DrawingGroup MakeTable(bool classic)
    {
        var image = new DrawingGroup();
        using (var dc = image.Open())
        {
            if (classic) dc.PushTransform(new TranslateTransform(ClassicOffset, 0));
            dc.DrawRoundedRectangle(Ink, null, new Rect(218, 17, 740, 738), 26, 26);
            dc.DrawRoundedRectangle(classic ? Blend(0xC484F5, 0x492272, 60) : Blend(0x737BD7, 0x2F397B, 60),
                new Pen(Paint(classic ? 0xE7C5FFu : 0xA1B3FCu), 2),
                new Rect(220, 12, 736, 736), 24, 24);
            dc.DrawRoundedRectangle(Ink, new Pen(Paint(0x151641), 3), new Rect(228, 20, 720, 720), 17, 17);
            var one = classic ? Blend(0x29184B, 0x3D225F) : Blend(0x17173E, 0x2F2D60);
            var two = classic ? Blend(0x1B103A, 0x2E194B) : Blend(0x121334, 0x242651);
            for (int i = 0; i < Cells.Length; i++)
                dc.DrawRoundedRectangle((i / Edge + i % Edge) % 2 == 0 ? one : two, null, Cells[i], 11, 11);
            if (classic) dc.Pop();
        }
        image.Freeze();
        return image;
    }

    private static void Caption(DrawingContext dc, string text, double x, double y, double size, Brush color,
        bool right = false)
    {
        var line = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            Font, size, color, 1);
        dc.DrawText(line, new Point(x - (right ? line.Width : 0), y - line.Height / 2 - size * .045));
    }

    private static void Light(DrawingContext dc, Rect area, Brush color, bool bright)
    {
        if (bright)
        {
            dc.PushOpacity(.19);
            dc.DrawRoundedRectangle(color, new Pen(color, 9), area, 11, 11);
            dc.Pop();
        }
        dc.DrawRoundedRectangle(null, new Pen(color, bright ? 4 : 2.5), area, 11, 11);
    }

    private void DrawPanel(DrawingContext dc, int source, double progress)
    {
        dc.DrawRoundedRectangle(Panel, PanelRim, new Rect(1008, panelY, 372, 126), 20, 20);
        Caption(dc, Words[Label.Target], 1035, panelY + 38, 29, Brushes.White);
        int amount = effect == null ? Game.Cleared :
            (int)Math.Round(effect.Cleared + (Game.Cleared - effect.Cleared) * progress);
        Caption(dc, $"{amount} / {Game.Goal}", 1353, panelY + 38, 32, Mint, true);
        dc.DrawRoundedRectangle(Ink, new Pen(Paint(0x4B5B9B), 1.8), new Rect(1035, panelY + 76, 318, 24), 12, 12);
        if (amount > 0) dc.DrawRoundedRectangle(Blend(0x8BFFD6, 0x14CD93), null,
            new Rect(1038, panelY + 79, Math.Min(1, (double)amount / Game.Goal) * 312, 18), 9, 9);

        dc.DrawRoundedRectangle(Panel, PanelRim, new Rect(1008, panelY + 150, 372,
            reserve[^1].Bottom - panelY - 132), 20, 20);
        Caption(dc, Words[Label.Reserve], 1034, panelY + 185, 29, Brushes.White);
        for (int i = 0; i < reserve.Length; i++)
        {
            int id = Bank + i, count = Game.Bonuses[i];
            var area = reserve[i];
            dc.DrawRoundedRectangle(Slot, new Pen(count > 0 ? Sky : Paint(0x36457D), 1.5), area, 11, 11);
            if (source == id || Hint?.From == id || effect?.Award == id)
                Light(dc, area, Hint?.From == id ? Gold : Mint, true);
            else if (hover == id && count > 0) Light(dc, area, Sky, false);
            dc.PushOpacity(count > 0 ? 1 : .48);
            Gem(dc, i + 1, Position(id), .82);
            dc.Pop();
            Caption(dc, $"×{count}", area.Right - 15, area.Y + 49, 30, count > 0 ? Brushes.White : Dim, true);
        }
    }

    private void ClassicPanel(DrawingContext dc, int source)
    {
        dc.DrawRoundedRectangle(Purple, Violet, new Rect(282, 64, 272, 274), 18, 18);
        Caption(dc, Words[Label.Target], 304, 99, 27, Brushes.White);
        for (int i = 0; i < Jewel.Targets.Count; i++)
        {
            int gem = Jewel.Targets[i], count = Math.Min(Game.Collected(gem), Jewel.PerColor);
            double y = 160 + i * 65;
            Stone(dc, gem, new Point(327, y), .65);
            Caption(dc, $"{count} / {Jewel.PerColor}", 531, y - 11, 23, count == Jewel.PerColor ? Mint : Brushes.White, true);
            dc.DrawRoundedRectangle(Ink, null, new Rect(373, y + 7, 158, 14), 7, 7);
            if (count > 0) dc.DrawRoundedRectangle(Blend(Cuts[gem - 1].Light, Cuts[gem - 1].Body), null,
                new Rect(374, y + 8, 156.0 * count / Jewel.PerColor, 12), 6, 6);
        }
        dc.DrawRoundedRectangle(Purple, Violet, new Rect(282, 366, 272, 316), 18, 18);
        Caption(dc, Words[Label.Reserve], 304, 398, 25, Brushes.White);
        for (int i = 0; i < reserve.Length; i++)
        {
            int id = ReserveId(i);
            dc.DrawRoundedRectangle(Ink, null, reserve[i], 10, 10);
            if (id < 0) continue;
            if (source == id || Hint?.From == id || effect?.Award == id || hover == id)
                Light(dc, reserve[i], Hint?.From == id ? Gold : Mint, true);
            Stone(dc, id - Bank + 1, Center(reserve[i]), .77);
        }
    }

    public override void Draw(DrawingContext dc)
    {
        double swap = Math.Clamp(elapsed.Elapsed.TotalMilliseconds / 120, 0, 1);
        double clear = Math.Clamp((elapsed.Elapsed.TotalMilliseconds - 120) / 320, 0, 1);
        int source = dragging ? pressed : selected;
        int target = dragging ? Destination(Pointer) : hover;
        dc.DrawDrawing(Game.IsClassic ? ClassicTable : Table);
        if (Game.IsClassic)
        {
            ClassicPanel(dc, source);
            if (effect != null && swap >= 1) { DrawCascade(dc, effect); return; }
        }
        else DrawPanel(dc, source, clear);
        ulong preview = Hint is Play tip && source < 0 ? Game.Preview(tip) : Game.Preview(new(source, target));
        for (int i = 0; i < Bank; i++)
        {
            bool suggested = Hint is Play h && (h.From == i || h.To == i);
            bool legal = source >= 0 && Game.CanPlay(new Play(source, i));
            if (suggested) Light(dc, Cell(i), Gold, true);
            else if (i == source || legal) Light(dc, Cell(i), Mint, i == source || i == target);
            else if ((preview & (1UL << i)) != 0) Light(dc, Cell(i), source < 0 ? Gold : Mint, false);
            else if (i == hover && Game.Grid[i] != 0) Light(dc, Cell(i), Sky, false);
            if (dragging && i == pressed) continue;
            if (effect is { } fx && swap < 1)
            {
                if (i != fx.Move.From && i != fx.Move.To) Stone(dc, fx.Swapped[i], Position(i));
                continue;
            }
            Stone(dc, Game.Grid[i], Position(i), i == source ? 1.08 : 1);
        }
        if (effect is { } animation) DrawEffect(dc, animation, swap, clear);
        if (Hint is Play hint && hint.From < Bank)
        {
            var vector = Position(hint.To) - Position(hint.From);
            var middle = Position(hint.From) + vector * .5;
            dc.PushTransform(new RotateTransform(Math.Atan2(vector.Y, vector.X) * 180 / Math.PI, middle.X, middle.Y));
            dc.PushTransform(new TranslateTransform(middle.X, middle.Y));
            dc.DrawGeometry(Gold, new Pen(Ink, 2), Geometry.Parse("M-17,-5 H2 V-13 L20,0 2,13 V5 H-17 Z"));
            dc.Pop();
            dc.Pop();
        }
        if (dragging) Stone(dc, pressed < Bank ? Game.Grid[pressed] : pressed - Bank + 1, Pointer, 1.13);
    }

    private void DrawCascade(DrawingContext dc, Effect fx)
    {
        double t = (elapsed.Elapsed.TotalMilliseconds - 120) / WaveTime;
        int index = Math.Min((int)t, Game.Waves.Count - 1);
        t = Math.Min(1, t - index);
        var wave = Game.Waves[index];
        var before = index == 0 ? fx.Swapped : Game.Waves[index - 1].Grid;
        dc.PushClip(new RectangleGeometry(new Rect(Left + Offset, Top, Edge * Step, Edge * Step)));
        for (int i = 0; i < Bank; i++)
        {
            if (t < .4)
                Stone(dc, before[i], Position(i), (wave.Removed & (1UL << i)) == 0 ? 1 : 1 - t / .4);
            else
            {
                double fall = (t - .4) / .6;
                Stone(dc, wave.Grid[i], Position(i) - new Vector(0, wave.Fall[i] * Step * (1 - fall * fall)));
            }
        }
        dc.Pop();
    }

    private void DrawEffect(DrawingContext dc, Effect fx, double swap, double clear)
    {
        var (from, to, _) = fx.Move;
        if (swap < 1)
        {
            double t = swap * swap * (3 - 2 * swap);
            Point goal = Position(to);
            if (from < Bank) Stone(dc, fx.Replaced, goal + (Position(from) - goal) * t);
            Stone(dc, fx.Swapped[to], fx.Start + (goal - fx.Start) * t, 1.05);
            return;
        }
        dc.PushOpacity(1 - clear);
        for (int i = 0; i < Bank; i++)
        {
            int gem = fx.Swapped[i];
            if (gem == 0 || Game.Grid[i] != 0) continue;
            Point at = Position(i);
            Gem(dc, gem, at, (1 - clear * clear) * 1.1);
            for (int n = 0; n < 6; n++)
            {
                double a = n * Math.PI / 3 + i, radius = 25 + clear * 40;
                var p = at + new Vector(Math.Cos(a), Math.Sin(a)) * radius;
                dc.DrawEllipse(n % 2 == 0 ? Brushes.White : Mint, null, p, 4, 4);
            }
        }
        dc.Pop();
    }

    private int Hit(Point p)
    {
        int left = Left + Offset;
        if (p.X >= left && p.X < left + Edge * Step && p.Y >= Top && p.Y < Top + Edge * Step)
            return (int)((p.Y - Top) / Step) * Edge + (int)((p.X - left) / Step);
        for (int i = 0; i < reserve.Length; i++)
            if (reserve[i].Contains(p)) return ReserveId(i);
        return -1;
    }

    private bool Available(int id) => id >= 0 && (id < Bank ? Game.Grid[id] != 0 : Game.Bonuses[id - Bank] > 0);
    private int Destination(Point p)
    {
        int id = Hit(p);
        if (pressed < 0 || pressed >= Bank || id < 0 || id >= Bank) return id;
        Vector d = p - anchor;
        if (Math.Max(Math.Abs(d.X), Math.Abs(d.Y)) < 30) return id;
        // A fast swipe still exchanges only the immediate neighbor on its main axis.
        return pressed + (Math.Abs(d.X) > Math.Abs(d.Y) ? Math.Sign(d.X) : Edge * Math.Sign(d.Y));
    }

    public override void Down(Point p)
    {
        anchor = p;
        pressed = hover = Hit(p);
        dragging = false;
        if (pressed < 0) selected = -1;
        Animate();
    }

    public override void Move(Point p)
    {
        int next = Hit(p);
        if (Available(pressed) && (p - anchor).Length > 8) dragging = true;
        if (hover == next && !dragging) return;
        hover = next;
        Animate();
    }

    public override void Up(Point p)
    {
        if (Available(pressed) && (p - anchor).Length > 8) dragging = true;
        int from = dragging ? pressed : selected, to = dragging ? Destination(p) : Hit(p);
        bool moved = dragging;
        dragging = false;
        int down = pressed;
        pressed = -1;
        if (from >= 0 && (moved || down == to) && Game.CanPlay(new Play(from, to)))
        {
            selected = -1;
            Exchange(new Play(from, to), moved ? p : Position(from));
            return;
        }
        if (!moved && down == to) selected = selected != to && Available(to) ? to : -1;
        Animate();
    }

    private void Exchange(Play move, Point start)
    {
        StopEffect();
        if (!Animations) { Commit(move); return; }
        int[] swapped = Game.Grid.ToArray(), oldBank = Game.Bonuses.ToArray();
        int cleared = Game.Cleared, prior = swapped[move.To];
        if (move.From >= Bank) swapped[move.To] = move.From - Bank + 1;
        else (swapped[move.From], swapped[move.To]) = (prior, swapped[move.From]);
        if (!Commit(move)) return;
        int added = Enumerable.Range(0, oldBank.Length).FirstOrDefault(i => Game.Bonuses[i] > oldBank[i], -1);
        effect = new Effect(move, swapped, prior, cleared, added >= 0 ? Bank + added : -1, start);
        elapsed.Restart();
        timer.Start();
        Animate();
    }

    private void StopEffect()
    {
        timer.Stop();
        elapsed.Reset();
        effect = null;
    }

    public override void Cancel()
    {
        StopEffect();
        dragging = false;
        selected = pressed = hover = -1;
    }

    private sealed record Cut(uint Dark, uint Body, uint Light, uint Flash, Point[] Outline);
    private static readonly Cut[] Cuts =
    [
        new(0x70011C, 0xEB092D, 0xFF465A, 0xFFD8CC,
            [new(-39,-9), new(-24,-29), new(0,-31), new(24,-29), new(39,-9), new(0,35)]),
        new(0x004931, 0x00B866, 0x23FA94, 0xBFFFD9,
            [new(-32,-22), new(-21,-33), new(21,-33), new(32,-22), new(32,22), new(21,33), new(-21,33), new(-32,22)]),
        new(0x081C84, 0x0071FA, 0x26C4FF, 0xCCFDFF,
            [new(0,-39), new(13,-19), new(25,-5), new(30,8), new(25,23), new(13,32),
             new(0,35), new(-13,32), new(-25,23), new(-30,8), new(-25,-5), new(-13,-19)]),
        new(0xA64800, 0xFFAC00, 0xFFE048, 0xFFFFC2,
            [new(0,-38), new(12,-13), new(39,-9), new(20,10), new(24,35), new(0,22),
             new(-24,35), new(-20,10), new(-39,-9), new(-12,-13)]),
        new(0x45006B, 0xA021DA, 0xE56BFF, 0xFFE0FF,
            [new(0,-39), new(29,-17), new(29,17), new(0,39), new(-29,17), new(-29,-17)]),
        new(0x8F1800, 0xFB5709, 0xFF9453, 0xFFE1B7,
            [new(0,-17), new(10,-28), new(25,-30), new(36,-20), new(37,-7), new(31,6), new(0,34),
             new(-31,6), new(-37,-7), new(-36,-20), new(-25,-30), new(-10,-28)])
    ];
    private static readonly DrawingGroup[] Jewels = Cuts.Select(Facets).ToArray();
    private static readonly DrawingGroup[] ClassicJewels =
    [
        Facets(Cuts[0] with { Outline = [new(-15,-34), new(15,-34), new(34,-15), new(34,15),
            new(15,34), new(-15,34), new(-34,15), new(-34,-15)] }),
        Facets(Cuts[1] with { Outline = [new(0,-39), new(39,0), new(0,39), new(-39,0)] }),
        Facets(Cuts[2] with { Outline = Enumerable.Range(0, 16).Select(i =>
            new Point(35 * Math.Cos(i * Math.PI / 8), 35 * Math.Sin(i * Math.PI / 8))).ToArray() }),
        Facets(Cuts[3] with { Body = 0xFFD800, Light = 0xFFF86E, Outline = [new(-27,-33), new(27,-33),
            new(33,-27), new(33,27), new(27,33), new(-27,33), new(-33,27), new(-33,-27)] }),
        Facets(Cuts[4] with { Outline = [new(0,-40), new(21,-16), new(21,16), new(0,40), new(-21,16), new(-21,-16)] })
    ];

    private void Stone(DrawingContext dc, int kind, Point at, double size = 1) =>
        Gem(dc, kind, at, size, Game.IsClassic);

    internal static void Gem(DrawingContext dc, int kind, Point at, double size = 1, bool classic = false)
    {
        if (kind == 0 || size <= 0) return;
        dc.PushTransform(new MatrixTransform(size, 0, 0, size, at.X, at.Y));
        dc.DrawDrawing((classic ? ClassicJewels : Jewels)[kind - 1]);
        dc.Pop();
    }

    private static StreamGeometry Polygon(params Point[] points)
    {
        var polygon = new StreamGeometry();
        using var c = polygon.Open();
        c.BeginFigure(points[0], true, true);
        for (int n = 1; n < points.Length; n++) c.LineTo(points[n], true, false);
        return polygon;
    }

    private static DrawingGroup Facets(Cut cut)
    {
        var image = new DrawingGroup();
        using (var dc = image.Open())
        {
            var shape = cut.Outline;
            var table = shape.Select(p => new Point(p.X * .57 - 1, p.Y * .55 - 3)).ToArray();
            var glow = Paint(cut.Light).Color;
            glow.A = 105;
            dc.DrawEllipse(new RadialGradientBrush(glow, Colors.Transparent), null, new Point(), 48, 48);
            var edge = Polygon(shape);
            dc.PushTransform(new TranslateTransform(0, 4));
            dc.DrawGeometry(Paint(cut.Dark), new Pen(Ink, 2), edge);
            dc.Pop();
            dc.DrawGeometry(Blend(cut.Flash, cut.Dark, 60), new Pen(Paint(cut.Light), 1.8), edge);
            var hairline = new Pen(new SolidColorBrush(Color.FromArgb(86, 255, 255, 255)), .8);
            for (int i = 0; i < shape.Length; i++)
            {
                int j = (i + 1) % shape.Length;
                bool lit = shape[i].Y + shape[j].Y + .5 * (shape[i].X + shape[j].X) < 0;
                var outer = lit ? Blend(cut.Flash, cut.Body, 68) : Blend(cut.Body, cut.Dark, 115);
                var inner = lit ? Blend(cut.Light, cut.Dark, 140) : Blend(cut.Dark, cut.Light, 40);
                dc.DrawGeometry(outer, hairline, Polygon(shape[i], shape[j], table[j]));
                dc.DrawGeometry(inner, hairline, Polygon(shape[i], table[j], table[i]));
            }
            var center = Polygon(table);
            dc.DrawGeometry(Blend(cut.Light, cut.Body, 70), hairline, center);
            dc.PushClip(center);
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(84, 255, 255, 255)), null,
                Polygon(new(-40,-20), new(20,-24), new(-6,0), new(-40,10)));
            dc.Pop();
            var spark = shape.MinBy(p => (p - new Point(-18, -22)).Length);
            dc.PushTransform(new TranslateTransform(spark.X, spark.Y));
            dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M0,-8 L1.5,-1.5 8,0 1.5,1.5 0,8 -1.5,1.5 -8,0 -1.5,-1.5 Z"));
            dc.Pop();
        }
        image.Freeze();
        return image;
    }
}
