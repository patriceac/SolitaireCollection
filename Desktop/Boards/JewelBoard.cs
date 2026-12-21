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
    private static readonly Rect[] Cells = Enumerable.Range(0, Bank)
        .Select(i => new Rect(Left + i % Edge * Step + 2, Top + i / Edge * Step + 2, Step - 4, Step - 4)).ToArray();
    private static readonly Brush Mint = Paint(0x66FFBC), Sky = Paint(0x85DDFF), Gold = Paint(0xFFDE61),
        Pale = Paint(0xCFDDFD), Dim = Paint(0x8498C4), Ink = Paint(0x090E31);
    private static readonly Brush Panel = Blend(0x173570, 0x101944), Slot = Blend(0x0C1336, 0x20285A);
    private static readonly Pen PanelRim = new(Paint(0x5173B6), 2);
    private static readonly Typeface Font = new(new FontFamily("Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    private static readonly DrawingGroup Table = MakeTable();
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
    public override bool Busy => effect != null && (Game.IsWon || elapsed.ElapsedMilliseconds < 120);

    public JewelBoard(Session session, Words words) : base(session, words)
    {
        int count = Game.Bonuses.Count;
        panelY = (760 - (226 + 111 * ((count + 1) / 2))) / 2.0;
        reserve = Enumerable.Range(0, count).Select(i => new Rect(
            1026 + (count % 2 == 1 && i == count - 1 ? 87 : i % 2 * 174), panelY + 220 + i / 2 * 111,
            162, 99)).ToArray();
        timer.Tick += (_, _) =>
        {
            if (elapsed.ElapsedMilliseconds >= 440) StopEffect();
            Animate();
        };
    }

    private static SolidColorBrush Paint(uint rgb) =>
        new(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
    private static LinearGradientBrush Blend(uint a, uint b, double angle = 90) =>
        new(Paint(a).Color, Paint(b).Color, angle);
    private static Point Center(Rect r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    private Point Position(int id) => id < Bank ? Center(Cells[id]) :
        Center(reserve[id - Bank]) - new Vector(34, 0);

    private static DrawingGroup MakeTable()
    {
        var image = new DrawingGroup();
        using (var dc = image.Open())
        {
            dc.DrawRoundedRectangle(Ink, null, new Rect(218, 17, 740, 738), 26, 26);
            dc.DrawRoundedRectangle(Blend(0x737BD7, 0x2F397B, 60), new Pen(Paint(0xA1B3FC), 2),
                new Rect(220, 12, 736, 736), 24, 24);
            dc.DrawRoundedRectangle(Ink, new Pen(Paint(0x151641), 3), new Rect(228, 20, 720, 720), 17, 17);
            var one = Blend(0x17173E, 0x2F2D60);
            var two = Blend(0x121334, 0x242651);
            for (int i = 0; i < Cells.Length; i++)
                dc.DrawRoundedRectangle((i / Edge + i % Edge) % 2 == 0 ? one : two, null, Cells[i], 11, 11);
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

    public override void Draw(DrawingContext dc)
    {
        double swap = Math.Clamp(elapsed.Elapsed.TotalMilliseconds / 120, 0, 1);
        double clear = Math.Clamp((elapsed.Elapsed.TotalMilliseconds - 120) / 320, 0, 1);
        int source = dragging ? pressed : selected;
        int target = dragging ? Destination(Pointer) : hover;
        dc.DrawDrawing(Table);
        DrawPanel(dc, source, clear);
        for (int i = 0; i < Bank; i++)
        {
            bool suggested = Hint is Play h && (h.From == i || h.To == i);
            bool legal = source >= 0 && Game.CanPlay(new Play(source, i));
            if (suggested) Light(dc, Cells[i], Gold, true);
            else if (i == source || legal) Light(dc, Cells[i], Mint, i == source || i == target);
            else if (i == hover && Game.Grid[i] != 0) Light(dc, Cells[i], Sky, false);
            if (dragging && i == pressed) continue;
            if (effect is { } fx && swap < 1)
            {
                if (i != fx.Move.From && i != fx.Move.To) Gem(dc, fx.Swapped[i], Position(i));
                continue;
            }
            Gem(dc, Game.Grid[i], Position(i), i == source ? 1.08 : 1);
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
        if (dragging) Gem(dc, pressed < Bank ? Game.Grid[pressed] : pressed - Bank + 1, Pointer, 1.13);
    }

    private void DrawEffect(DrawingContext dc, Effect fx, double swap, double clear)
    {
        var (from, to, _) = fx.Move;
        if (swap < 1)
        {
            double t = swap * swap * (3 - 2 * swap);
            Point goal = Position(to);
            if (from < Bank) Gem(dc, fx.Replaced, goal + (Position(from) - goal) * t);
            Gem(dc, fx.Swapped[to], fx.Start + (goal - fx.Start) * t, 1.05);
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
        if (p.X >= Left && p.X < Left + Edge * Step && p.Y >= Top && p.Y < Top + Edge * Step)
            return (int)((p.Y - Top) / Step) * Edge + (int)((p.X - Left) / Step);
        for (int i = 0; i < reserve.Length; i++)
            if (reserve[i].Contains(p)) return Bank + i;
        return -1;
    }

    private bool Available(int id) => id >= 0 && (id < Bank ? Game.Grid[id] != 0 : Game.Bonuses[id - Bank] > 0);
    private int Destination(Point p)
    {
        int id = Hit(p);
        if (id != pressed || id < 0 || id >= Bank) return id;
        Vector d = p - anchor;
        if (Math.Max(Math.Abs(d.X), Math.Abs(d.Y)) < 30) return id;
        return id + (Math.Abs(d.X) > Math.Abs(d.Y) ? Math.Sign(d.X) : Edge * Math.Sign(d.Y));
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

    internal static void Gem(DrawingContext dc, int kind, Point at, double size = 1)
    {
        if (kind == 0 || size <= 0) return;
        dc.PushTransform(new MatrixTransform(size, 0, 0, size, at.X, at.Y));
        dc.DrawDrawing(Jewels[kind - 1]);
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
