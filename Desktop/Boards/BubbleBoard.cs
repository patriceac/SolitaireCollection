using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolitaireCollection.Core;

namespace SolitaireCollection.Desktop;

internal sealed class BubbleBoard : Board
{
    private const double Diameter = 47, Top = 14, Left = 800 - Diameter * Bubble.Width / 2;
    private const double Danger = Top + (.5 + (Bubble.DangerRow - .5) * Bubble.RowHeight) * Diameter;
    private static readonly Rect Field = new(Left, Top, Diameter * Bubble.Width, 731);
    private static readonly Point Origin = Screen(Bubble.Launcher);
    private static readonly Brush Navy = Ink(0x041735), Mint = Ink(0x7dffcf), Ice = Ink(0xaff6ff);
    private static readonly Brush Brass = Metal(0xa34b18, 0xffdf6f, 0xfffaaf, 0xef992e, 0x7c3918);
    private static readonly Brush Steel = Metal(0x0b3262, 0x428bbc, 0xd8f6ff, 0x267ca5, 0x0d2754);
    private static readonly DrawingGroup Backdrop = Picture(DrawBackdrop);
    private static readonly DrawingGroup DuskLane = Picture(dc => DrawLane(dc, true));
    private static readonly DrawingGroup Turret = Picture(DrawTurret);
    private static readonly uint[] Tints = [0, 0x29daff, 0xff4a66, 0x79ff48, 0xffdb25, 0xaf71ff, 0xff54dc];
    private static readonly DrawingGroup[] Balls =
    [
        new(), BubbleArt(0x86fbff, 0x00bffe, 0x0436bd), BubbleArt(0xff9d94, 0xff2449, 0xaa002b),
        BubbleArt(0xd3ff83, 0x51e62e, 0x007e49), BubbleArt(0xffffad, 0xffdf1a, 0xe87500),
        BubbleArt(0xdeb1ff, 0x9744ff, 0x4c0fad), BubbleArt(0xffbbf3, 0xff44c7, 0xb30480)
    ];
    private readonly DispatcherTimer timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch clock = new();
    private readonly FormattedText swap, misses;
    private Bubble Game => (Bubble)Round;
    private int angle, reserve, pressed;
    private bool aiming;
    private Flight? flight;
    private readonly record struct Orb(int Id, Point At, int Color);
    private sealed record Flight(int Angle, Point[] Path, double Distance, Orb[] Before, int[] Queue, int Misses)
    {
        public double Travel => Math.Clamp(Distance / 2, 110, 475);
        public List<Orb> Burst { get; } = [];
    }

    public BubbleBoard(Session session, Words words) : base(session, words)
    {
        swap = Caption(words[Label.Swap]);
        misses = Caption(words[Game.IsClassic ? Label.Shots : Label.Misses]);
        timer.Tick += (_, _) =>
        {
            if (flight is null || clock.Elapsed.TotalMilliseconds >= flight.Travel + 265)
            {
                StopFlight();
                Refresh();
            }
            else Animate();
        };
    }

    public override bool Busy => flight != null;
    public override string Status => $"{Words[Label.Remaining]}  {Game.Cells.Count(c => c != 0)}";
    private static Point Screen(Point2 p) => new(Left + Diameter * p.X, Top + Diameter * p.Y);
    private int Reserves => Game.IsClassic ? 3 : 4;
    private Point Spare(int index) => Game.IsClassic
        ? new(Origin.X + 49 + index * 55, Origin.Y + 9)
        : new(Origin.X + 27 + index * 51, Origin.Y + 9);
    private static Color Rgb(uint rgb, byte alpha = 255) =>
        Color.FromArgb(alpha, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    private static Brush Ink(uint rgb, byte alpha = 255) => new SolidColorBrush(Rgb(rgb, alpha));
    private static Brush Metal(params uint[] colors)
    {
        var fill = new LinearGradientBrush(new GradientStopCollection(), 0);
        for (int i = 0; i < colors.Length; i++)
            fill.GradientStops.Add(new GradientStop(Rgb(colors[i]), i / (colors.Length - 1.0)));
        return fill;
    }

    private static DrawingGroup Picture(Action<DrawingContext> draw)
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open()) draw(dc);
        drawing.Freeze();
        return drawing;
    }

    private static FormattedText Caption(string text, double size = 18)
    {
        var caption = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI Semibold"), size, Brushes.White, 1);
        if (caption.Width > 190) caption.SetFontSize(size * 190 / caption.Width);
        return caption;
    }

    private static DrawingGroup BubbleArt(uint light, uint mid, uint dark) => Picture(dc =>
    {
        var fill = new RadialGradientBrush
        {
            GradientOrigin = new Point(.33, .21), Center = new Point(.48, .5), RadiusX = .53, RadiusY = .53,
            GradientStops =
            {
                new(Rgb(light), 0), new(Rgb(mid), .39), new(Rgb(dark), .81),
                new(Rgb(mid), .94), new(Rgb(light), 1)
            }
        };
        dc.DrawEllipse(Ink(0x010b29, 130), null, new Point(0, 2), 23.2, 23.2);
        dc.DrawEllipse(fill, new Pen(Ink(light, 240), 1), new Point(), 22.4, 22.4);
        dc.DrawGeometry(Ink(0xffffff, 67), null,
            Geometry.Parse("M-18,-7 C-11,-24 10,-23 17,-9 C8,-14 -9,0 -18,-7 Z"));
        dc.DrawGeometry(Ink(light, 85), null,
            Geometry.Parse("M-21,0 C-9,11 6,-10 21,-4 C5,-6 -10,18 -21,4 Z"));
        dc.DrawGeometry(Ink(0xffffff, 240), null,
            Geometry.Parse("M-15,-9 C-15,-14 -5,-19 -3,-16 C0,-12 -12,-6 -15,-9 Z"));
        dc.DrawEllipse(Brushes.White, null, new Point(1, -16), 1.8, 1.5);
        dc.DrawGeometry(Ink(light, 225), null,
            Geometry.Parse("M-14,13 C-4,24 13,19 17,8 C10,17 -5,18 -14,13 Z"));
        dc.DrawEllipse(Ink(0xffffff, 207), null, new Point(13, 12), 2.2, 1.3);
    });

    private int Palette(int color) => Game.IsClassic && color == 2 ? 6 : color;

    private void DrawBall(DrawingContext dc, Point p, int color, double scale = 1)
    {
        if (color == 0) return;
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, p.X, p.Y));
        dc.DrawDrawing(Balls[Palette(color)]);
        dc.Pop();
    }

    private static void DrawBackdrop(DrawingContext dc)
    {
        var glass = new RadialGradientBrush
        {
            GradientOrigin = new Point(.43, .4), RadiusX = .52, RadiusY = .52,
            GradientStops =
            {
                new(Rgb(0x222266, 0), 0), new(Rgb(0x9a6bff, 30), .79),
                new(Rgb(0x15cdee, 65), .96), new(Rgb(0xc3eeff, 130), 1)
            }
        };
        foreach (var (x, y, radius) in new[] { (104, 120, 166), (319, 245, 51), (365, 102, 24),
                     (183, 688, 117), (412, 544, 37), (1260, 192, 86), (1474, 85, 32),
                     (1503, 601, 191), (1250, 510, 43), (1189, 661, 20) })
        {
            dc.DrawEllipse(glass, new Pen(Ink(0xbdeeff, 92), 1.2), new Point(x, y), radius, radius);
            dc.PushTransform(new RotateTransform(-32, x, y));
            dc.DrawEllipse(Ink(0xeaffff, 75), null, new Point(x, y - radius * .87), .26 * radius, .042 * radius);
            dc.Pop();
        }
        var rng = new Random(35);
        for (int i = 0; i < 95; i++)
        {
            var dot = new Point(rng.Next(1600), rng.Next(760));
            double r = .6 + rng.NextDouble() * 2.5;
            dc.DrawEllipse(Ink(0xb2eaff, (byte)rng.Next(34, 144)), null, dot, r, r);
        }

        DrawLane(dc, false);
    }

    private static void DrawLane(DrawingContext dc, bool classic)
    {
        if (classic)
        {
            var shade = new LinearGradientBrush(Rgb(0x250e4b, 26), Rgb(0x1d0c43, 73), 90);
            dc.DrawRoundedRectangle(shade, new Pen(Ink(0xf0cdff, 105), 1.5), Field, 8, 8);
            dc.DrawRoundedRectangle(null, new Pen(Ink(0xc285ff, 42), 4), Rect.Inflate(Field, 3, 3), 9, 9);
            dc.DrawRoundedRectangle(new LinearGradientBrush(Rgb(0x280e46, 0), Rgb(0x23133e, 209), 90),
                null, new Rect(Left, 608, Field.Width, 137), 8, 8);
            return;
        }
        else
        {
            var basin = new LinearGradientBrush(Rgb(0x07214c), Rgb(0x073571), 90);
            dc.DrawRoundedRectangle(Navy, new Pen(Ink(0x0e508e), 3), Rect.Inflate(Field, 9, 9), 15, 15);
            dc.DrawRoundedRectangle(basin, new Pen(Steel, 5), Rect.Inflate(Field, 3, 3), 9, 9);
            dc.DrawRoundedRectangle(null, new Pen(Ink(0xbfeaff, 220), 1.4), Field, 5, 5);
        }
        Warning(dc);
        foreach (int side in new[] { -1, 1 })
            dc.DrawRoundedRectangle(Navy, new Pen(Ink(0x418ec5), 2),
                new Rect(800 + side * 154 - 102, Origin.Y - 17, 204, 52), 25, 25);
    }

    private static void Warning(DrawingContext dc)
    {
        dc.DrawRectangle(new LinearGradientBrush(Rgb(0xff5467, 42), Rgb(0x400927, 0), 90),
            null, new Rect(Left, Danger, Field.Width, 56));
        var warning = new Pen(Ink(0xff7985), 2.7) { DashStyle = new DashStyle([4, 3], 0) };
        dc.DrawLine(warning, new Point(Left, Danger), new Point(Field.Right, Danger));
        foreach (int side in new[] { -1, 1 })
        {
            dc.PushTransform(new MatrixTransform(side, 0, 0, 1, 800 + side * Field.Width / 2, Danger));
            dc.DrawGeometry(Ink(0xff566b), new Pen(Ink(0xffb49e), 1.5),
                Geometry.Parse("M-12,0 L13,-10 L19,-10 L19,10 L13,10 Z"));
            dc.Pop();
        }
    }

    private static void DrawTurret(DrawingContext dc)
    {
        // Local origin is the pivot. Only the barrel moves with the aim.
        dc.DrawGeometry(Brass, new Pen(Navy, 3),
            Geometry.Parse("M-27,-18 L-20,-41 L-17,-62 L17,-62 L20,-41 L27,-18 Z"));
        dc.DrawRoundedRectangle(Steel, new Pen(Navy, 1.5), new Rect(-13, -61, 26, 42), 4, 4);
        dc.DrawRoundedRectangle(Brass, new Pen(Navy, 2), new Rect(-23, -67, 46, 13), 4, 4);
        dc.DrawLine(new Pen(Ice, 2), new Point(-16, -64), new Point(16, -64));
        dc.DrawGeometry(Mint, null, Geometry.Parse("M-7,-72 L0,-81 L7,-72 Z"));
    }

    private void DrawPlatform(DrawingContext dc, int loaded, IReadOnlyList<int> queue)
    {
        void Write(FormattedText text, double x, double y) =>
            dc.DrawText(text, new Point(x - text.Width / 2, y - text.Height / 2));
        var rim = new Pen(Ink(0xe4beff), 2);
        var aura = new RadialGradientBrush(Rgb(0xffe6ff, 240), Rgb(0xbc56ff, 0));
        dc.DrawEllipse(aura, null, new Point(800, 715), 105, 50);
        dc.DrawRoundedRectangle(new LinearGradientBrush(Rgb(0x963bdb), Rgb(0x360c68), 90),
            rim, new Rect(739, 725, 122, 33), 15, 15);
        dc.DrawEllipse(Metal(0x9a43fd, 0xffc4ff, 0xffffff, 0xffc4ff, 0x9a43fd), rim, new Point(800, 725), 60, 4);
        var count = Caption(Game.ShotsLeft.ToString(CultureInfo.CurrentCulture), 26);
        if (Game.ShotsLeft <= 5) count.SetForegroundBrush(Ink(0xffdf71));
        Write(count, 800, 741);
        if (loaded != 0)
        {
            dc.DrawEllipse(new RadialGradientBrush(Rgb(Tints[Palette(loaded)], 210), Rgb(0xba50ff, 0)), null, Origin, 55, 55);
            DrawBall(dc, Origin, loaded, 1.05);
        }
        Write(swap, 959, 653);
        for (int i = 1; i <= Reserves; i++)
        {
            var pos = Spare(i);
            dc.DrawEllipse(Ink(0x1f093b, 220), reserve == i ? new Pen(Mint, 3) : rim, pos, 25, 25);
            DrawBall(dc, pos, queue[i], reserve == i ? .98 : .86);
        }
        int progress = Game.Matched % Bubble.BonusTarget;
        Write(Caption($"+{Bubble.BonusShots} {misses.Text}"), 642, 653);
        Write(Caption($"{progress} / {Bubble.BonusTarget}", 25), 642, 692);
        dc.DrawRoundedRectangle(Ink(0x1b0e32), rim, new Rect(565, 715, 154, 12), 6, 6);
        if (progress > 0) dc.DrawRoundedRectangle(Mint, null,
            new Rect(567, 717, 150d * progress / Bubble.BonusTarget, 8), 4, 4);
    }

    private void DrawLauncher(DrawingContext dc, int aim, int loaded, IReadOnlyList<int> queue, int left)
    {
        if (Game.IsClassic) { DrawPlatform(dc, loaded, queue); return; }
        dc.DrawText(misses, new Point(646 - misses.Width / 2, 646 - misses.Height / 2));
        dc.DrawText(swap, new Point(954 - swap.Width / 2, 646 - swap.Height / 2));
        for (int i = 0; i < Game.MissLimit; i++)
        {
            var at = new Point(646 + (i - (Game.MissLimit - 1) / 2.0) * 30, Origin.Y + 9);
            var light = left == 1 ? Ink(0xff6566) : Mint;
            dc.DrawEllipse(i < left ? light : Ink(0x133565), new Pen(Ink(0x448ec2), 1.5), at, 10.5, 10.5);
            if (i < left) dc.DrawEllipse(Brushes.White, null, at + new Vector(-3, -4), 2.7, 1.8);
        }
        for (int i = 1; i < queue.Count; i++)
        {
            var pos = Spare(i);
            if (reserve == i) dc.DrawEllipse(null, new Pen(Mint, 3), pos, 24, 24);
            DrawBall(dc, pos, queue[i], reserve == i ? .98 : .87);
        }
        dc.PushTransform(new TranslateTransform(Origin.X, Origin.Y));
        dc.DrawRoundedRectangle(Steel, new Pen(Navy, 3), new Rect(-50, 23, 100, 21), 9, 9);
        dc.DrawRoundedRectangle(Navy, null, new Rect(-32, 32, 64, 8), 3, 3);
        dc.PushTransform(new RotateTransform(aim / 10.0));
        dc.DrawDrawing(Turret);
        if (loaded != 0)
        {
            var tint = Tints[Palette(loaded)];
            dc.DrawRoundedRectangle(Ink(tint, 205), new Pen(Ice, 1.2), new Rect(-6, -52, 12, 19), 4, 4);
            dc.DrawEllipse(new RadialGradientBrush(Rgb(tint, 182), Rgb(tint, 0)), null, new Point(0, -74), 24, 21);
        }
        dc.Pop();
        dc.DrawEllipse(Brass, new Pen(Navy, 3), new Point(), 40, 40);
        dc.DrawEllipse(Navy, new Pen(Ice, 1.4), new Point(), 31, 31);
        for (int i = 0; i < 8; i++)
        {
            var pos = new Point(35 * Math.Cos(i * Math.PI / 4), 35 * Math.Sin(i * Math.PI / 4));
            dc.DrawEllipse(Ink(0x85451e), null, pos, 2.5, 2.5);
            dc.DrawEllipse(Ink(0xffefb7), null, pos + new Vector(0, -1), 1.7, 1.7);
        }
        DrawBall(dc, new Point(), loaded, 1.18);
        dc.Pop();
    }

    private void DrawGuide(DrawingContext dc, Shot shot, bool hint)
    {
        var tint = Tints[Palette(Game.Queue[0])];
        var glow = new RadialGradientBrush(Rgb(tint, 234), Rgb(tint, 0));
        var fill = Ink(tint);
        var target = Screen(shot.Path[^1]);
        if (hint || aiming)
        {
            var (group, _) = Game.Preview(shot);
            if (group.Count >= 3)
            {
                var rim = new Pen(hint ? Ink(0xffdd59) : Mint, 2.5);
                foreach (int i in group)
                    if (i != shot.Cell) dc.DrawEllipse(null, rim, Screen(Game.Center(i)), 22, 22);
            }
        }
        double next = Game.IsClassic ? 49 : 90;
        for (int i = 1; i < shot.Path.Count; i++)
        {
            var a = Screen(shot.Path[i - 1]);
            var b = Screen(shot.Path[i]);
            var segment = b - a;
            double length = segment.Length;
            for (; next < length; next += Game.IsClassic ? 30 : 21)
            {
                var p = a + segment * (next / length);
                if ((p - target).LengthSquared < 26 * 26) continue;
                dc.DrawEllipse(glow, null, p, 16, 16);
                dc.DrawEllipse(fill, null, p, 5, 5);
                double core = Game.IsClassic ? 3.8 : 2.6;
                dc.DrawEllipse(Brushes.White, null, p, core, core);
            }
            next -= length;
            if (i < shot.Path.Count - 2) dc.DrawEllipse(fill, new Pen(Brushes.White, 2), b, 7, 7);
        }
        dc.PushOpacity(hint ? .78 : .45);
        DrawBall(dc, target, Game.Queue[0]);
        dc.Pop();
        dc.DrawEllipse(null, new Pen(hint ? Ink(0xffdd59) : fill, hint ? 4 : 2), target, 23, 23);
    }

    private static Point Along(Flight shot, double distance)
    {
        for (int i = 1; i < shot.Path.Length; i++)
        {
            var direction = shot.Path[i] - shot.Path[i - 1];
            double length = direction.Length;
            if (length > 0 && distance <= length) return shot.Path[i - 1] + direction * (distance / length);
            distance -= length;
        }
        return shot.Path[^1];
    }

    private void DrawBurst(DrawingContext dc, Flight shot, double progress)
    {
        dc.PushOpacity(1 - progress);
        var ring = new Pen(Ice, 3 * (1 - progress));
        foreach (var orb in shot.Burst)
        {
            if (orb.Color != shot.Queue[0])
            {
                DrawBall(dc, orb.At + new Vector(0, progress * progress * 155), orb.Color, 1 - .35 * progress);
                continue;
            }
            dc.DrawEllipse(null, ring, orb.At, 18 + 22 * progress, 18 + 22 * progress);
            for (int i = 0; i < 6; i++)
            {
                double rad = i * Math.PI / 3 + orb.Id * .7;
                var at = orb.At + new Vector(Math.Cos(rad), Math.Sin(rad)) * (9 + 45 * progress);
                DrawBall(dc, at + new Vector(0, progress * progress * 22), orb.Color, .26 - .14 * progress);
            }
        }
        dc.Pop();
    }

    public override void Draw(DrawingContext dc)
    {
        dc.DrawDrawing(Game.IsClassic ? DuskLane : Backdrop);
        if (Game.IsClassic && Game.Cells.Skip((Bubble.DangerRow - 2) * Bubble.Width).Any(c => c != 0)) Warning(dc);
        var shot = flight;
        double elapsed = clock.Elapsed.TotalMilliseconds;
        bool airborne = shot != null && elapsed < shot.Travel;
        double impact = shot == null ? 1 : Math.Clamp((elapsed - shot.Travel) / 265, 0, 1);
        bool hint = !aiming && Hint is { From: Bubble.Shoot };
        int aim = shot?.Angle ?? (hint ? Hint!.Value.To : angle);
        dc.PushClip(new RectangleGeometry(Field));
        if (airborne)
        {
            foreach (var orb in shot!.Before) DrawBall(dc, orb.At, orb.Color);
        }
        else
        {
            double shift = shot != null && Game.MissesLeft > shot.Misses ?
                -Bubble.RowHeight * Diameter * (1 - impact) * (1 - impact) : 0;
            for (int id = 0; id < Game.Cells.Count; id++)
                if (Game.Cells[id] != 0)
                    DrawBall(dc, Screen(Game.Center(id)) + new Vector(0, shift), Game.Cells[id]);
            if (shot != null) DrawBurst(dc, shot, impact);
        }
        if (shot == null && Game.Trace(aim) is Shot trace) DrawGuide(dc, trace, hint);
        dc.Pop();

        var queue = airborne ? shot!.Queue : Game.Queue;
        DrawLauncher(dc, aim, airborne ? 0 : queue[0], queue, airborne ? shot!.Misses : Game.MissesLeft);
        if (airborne)
        {
            double distance = shot!.Distance * elapsed / shot.Travel;
            for (int i = 3; i >= 0; i--)
            {
                if (distance < i * 14) continue;
                dc.PushOpacity(i == 0 ? 1 : .29 / i);
                DrawBall(dc, Along(shot, distance - i * 14), queue[0], 1 - i * .12);
                dc.Pop();
            }
        }
    }

    private bool Fire(int aim)
    {
        if (Busy || Game.Trace(aim) is not Shot shot) return false;
        angle = aim;
        if (!Animations) return Commit(new Play(Bubble.Shoot, aim));
        int score = Game.Score;
        var path = shot.Path.Select(Screen).ToArray();
        var before = Game.Cells.Select((c, i) => new Orb(i, Screen(Game.Center(i)), c)).Where(o => o.Color != 0).ToArray();
        double length = 0;
        for (int i = 1; i < path.Length; i++) length += (path[i] - path[i - 1]).Length;
        var animation = new Flight(aim, path, length, before, Game.Queue.ToArray(), Game.MissesLeft);
        flight = animation;
        if (!Commit(new Play(Bubble.Shoot, aim))) { StopFlight(); return false; }
        if (flight == null) return true;
        if (Game.Score > score)
        {
            animation.Burst.AddRange(before.Where(o => Game.Cells[o.Id] == 0));
            animation.Burst.Add(new Orb(shot.Cell, path[^1], animation.Queue[0]));
        }
        clock.Restart();
        timer.Start();
        return true;
    }

    private int ReserveAt(Point p)
    {
        for (int i = 1; i <= Reserves; i++)
            if ((p - Spare(i)).LengthSquared < 25 * 25) return i;
        return 0;
    }

    private static int AimAt(Point p) => Math.Clamp(
        (int)Math.Round(Math.Atan2(p.X - Origin.X, Math.Max(0, Origin.Y - p.Y)) * 1800 / Math.PI),
        -Bubble.MaxAngle, Bubble.MaxAngle);

    public override void Down(Point p)
    {
        pressed = reserve = ReserveAt(p);
        aiming = pressed == 0 && Field.Contains(p) && (p.Y <= Origin.Y - 20 || (p - Origin).Length <= 40);
        if (aiming) angle = ShotAngle(p);
        Animate();
    }

    private int ShotAngle(Point p)
    {
        if ((p - Origin).Length <= 40) return Hint?.To ?? angle;
        if (Hint is { From: Bubble.Shoot } hint && Game.Trace(hint.To) is Shot predicted &&
            (p - Screen(predicted.Path[^1])).Length <= 28) return hint.To;
        return AimAt(p);
    }

    public override void Move(Point p)
    {
        reserve = ReserveAt(p);
        // Moving from the Hint button to the suggested bank-shot target crosses the field.
        // Keep the guide visible until the player deliberately starts another aim.
        if (aiming || Hint == null && Field.Contains(p) && p.Y < Origin.Y - 20)
        {
            angle = ShotAngle(p);
            if (Hint is Play hint && hint.To != angle) Hint = null;
        }
        Animate();
    }

    public override void Up(Point p)
    {
        bool fire = aiming && Field.Contains(p) && p.Y <= Origin.Y + 40 && ReserveAt(p) == 0;
        int swapIndex = pressed;
        aiming = false;
        pressed = 0;
        if (fire) Fire(ShotAngle(p));
        else if (swapIndex != 0 && swapIndex == ReserveAt(p)) Commit(new Play(Bubble.Swap, swapIndex));
        Animate();
    }

    public override bool KeyDown(Key key)
    {
        if (Busy) return false;
        if (key is Key.Space or Key.Enter) return Fire(Hint?.To ?? angle);
        int slot = key is >= Key.D1 and <= Key.D4 ? key - Key.D0 : key - Key.NumPad0;
        if (slot >= 1 && slot <= Reserves) return Commit(new Play(Bubble.Swap, slot));
        if (key is not (Key.Left or Key.Right)) return false;
        angle = Math.Clamp((Hint?.To ?? angle) + (key == Key.Left ? -10 : 10), -Bubble.MaxAngle, Bubble.MaxAngle);
        Hint = null;
        Animate();
        return true;
    }

    private void StopFlight()
    {
        timer.Stop();
        clock.Reset();
        flight = null;
    }

    public override void Cancel()
    {
        StopFlight();
        pressed = reserve = 0;
        aiming = false;
    }
}
