using SolitaireCollection.Core;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed class Mahjong3DBoard : Board
{
    private Mahjong3D Game => (Mahjong3D)Round;
    private bool Classic => Session.Option == Mahjong3D.Classic;
    private static readonly Point LeftArrow = new(256, 634), RightArrow = new(1344, 634);
    private static readonly Rect ShuffleButton = new(650, 337, 300, 86);
    private static readonly Rect FaceBox = new(-49, -49, 98, 98);
    private const int Ten = 18;
    private static readonly DrawingGroup[] Symbols = Enumerable.Range(0, Ten + 1).Select(MakeSymbol).ToArray();
    private static readonly Brush[] Tops = [Blend("#FFFFFF", "#E9F0FB"), Blend("#FFFAC0", "#FFD130"),
        Blend("#FEFFFF", "#A9D7FF"), Blend("#F2FFF8", "#86FFC3")];
    private static readonly Brush[] Lefts = [Blend("#FFFFFF", "#CBD7EA"), Blend("#FFF280", "#E59609"),
        Blend("#EEF9FF", "#80AFE4"), Blend("#ECFFF5", "#89F7B9")];
    private static readonly Brush[] Rights = [Blend("#F3F8FF", "#B2C2DC"), Blend("#FFE354", "#AD6505"),
        Blend("#C7E4FF", "#7190B9"), Blend("#D6FFE5", "#6DDFA2")];
    private static readonly Brush Shadow = new RadialGradientBrush(UI.ColorOf("#BC00102C"), UI.ColorOf("#0000102C"));
    private static readonly Brush CubeShade = UI.Ink("#690D1530");
    private static readonly Brush ArrowFill = Blend("#FFD6FF", "#AD64E9");
    private static readonly Pen Bevel = new(UI.Ink("#97FFFFFF"), 1.8);
    private static readonly Pen Edge = new(UI.Ink("#76614738"), 1.65);
    private static readonly Pen ArrowEdge = new(UI.Ink("#E7CBFF"), 2.8);
    private static readonly Geometry Arrow = Geometry.Parse("M-91,0 L-42,-39 L9,0 H-23 Q-5,25 85,28 Q-16,59 -59,0 Z");
    private static readonly Brush Mint = UI.Ink("#42FFAA"), Amber = UI.Ink("#FFE15F");
    private static readonly Brush Ivory = UI.Ink("#CEDBED");
    private Dictionary<(int, int, int), int> positions = [];
    private int shownLevel, shownTicks;
    private int bonusSeconds;
    private readonly DispatcherTimer comboTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly List<(int Id, Point Center)> order = [];
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch motion = new();
    private Geometry outline = Geometry.Empty;
    private Point anchor;
    private double angle = Math.PI / 4, tilt = .34, originAngle, originTilt, target;
    private int selected = -1, hover = -1, pressed = -1, hoveredArrow;
    private bool down, dragging;
    private bool Stuck => Game.Hint() == Mahjong3D.Shuffle;
    private bool Suggested(int id) => Hint is Play h && (h.From == id || h.To == id);

    public Mahjong3DBoard(Session session, Words words) : base(session, words)
    {
        comboTimer.Tick += (_, _) =>
        {
            int ticks = Game.ComboTicks(Session.Seconds);
            if (ticks == 0) comboTimer.Stop();
            if (ticks != shownTicks) Animate();
        };
        timer.Tick += (_, _) =>
        {
            double t = Math.Min(1, motion.Elapsed.TotalMilliseconds / 280);
            angle = target + (originAngle - target) * (1 - t) * (1 - t) * (1 - t);
            if (t == 1) timer.Stop();
            Animate();
        };
    }

    public override string Status => Stuck ? Words[Label.ShuffleHint] :
        Classic ? $"{Words[Label.Level]} {Game.Level} / {Game.LevelCount}   ·   {Words[Label.Remaining]} {Game.Remaining}" :
        new Translation("Matching Pairs", "Paires de cubes", "Parejas de cubos").In(Words.Active) +
        (Game.ComboAt(Session.Seconds) is int combo and > 1 ? $"   ×{combo}" : "");

    private static Brush Blend(string light, string dark) =>
        new LinearGradientBrush(UI.ColorOf(light), UI.ColorOf(dark), 65);

    // The local axes project a unit cube onto the table. Both picking and drawing
    // use its projected outline and the same back-to-front order at every angle.
    public override void Draw(DrawingContext dc)
    {
        if (shownLevel != Game.Level)
        {
            shownLevel = Game.Level;
            positions = Game.Cubes.ToDictionary(c => (c.X, c.Y, c.Z), c => c.Id);
        }
        if (Classic || Game.ComboTicks(Session.Seconds) > 0) DrawCombo(dc);
        double cos = Math.Cos(angle), sin = Math.Sin(angle);
        double rise = Math.Sqrt(1 - tilt * tilt), mid = (Game.Cubes.Max(c => c.X)) / 2.0;
        Vector x = new(cos, tilt * sin), y = new(-sin, tilt * cos), z = new(0, rise);
        Vector Center(MahjongCube c) => (c.X - mid) * x + (c.Y - mid) * y - (c.Z + .5) * z;
        double radius = (Math.Abs(cos) + Math.Abs(sin)) * .5;
        double top = Game.Cubes.Min(c => Center(c).Y) - radius * tilt - rise * .5;
        double bottom = Game.Cubes.Max(c => Center(c).Y) + radius * tilt + rise * .5;
        double scale = Math.Min(896 / ((2 * mid + 1) * Math.Sqrt(2)), 650 / (bottom - top));
        Point origin = new(800, 400 - scale * (top + bottom) / 2);
        Vector left = x * (sin < 0 ? -scale : scale), right = y * (cos < 0 ? -scale : scale);
        if (left.X > right.X) (left, right) = (right, left);
        Vector vertical = z * scale;
        Point back = new Point() - (left + right + vertical) * .5;
        Point front = back + left + right;
        outline = RoundOutline([back, back + right, back + right + vertical,
            front + vertical, back + left + vertical, back + left], scale * .075);
        dc.DrawEllipse(Shadow, null, new Point(800, origin.Y + bottom * scale - 51), 500, 94);
        order.Clear();
        foreach (var cube in Game.Cubes.Where(c => !Game.IsRemoved(c.Id))
            .OrderBy(c => rise * (sin * c.X + cos * c.Y) + tilt * c.Z))
        {
            Point center = origin + Center(cube) * scale;
            order.Add((cube.Id, center));
            dc.PushTransform(new TranslateTransform(center.X, center.Y));
            bool marked = Suggested(cube.Id);
            // A hint makes intervening blocks translucent. A free cube can sit
            // under a suspended layer, hidden even from a nearly vertical view.
            bool veil = !marked && Hint is { From: >= 0 } && order.Any(it =>
                Suggested(it.Id) && (it.Center - center).Length < scale * 1.7);
            if (veil) dc.PushOpacity(.16);
            bool active = selected == cube.Id || hover == cube.Id && Game.IsFree(cube.Id);
            int symbol = Classic && cube.Face == Mahjong3D.Clock ? Ten : cube.Face;
            int material = active ? 3 : cube.Bonus || cube.Face == Mahjong3D.Gold || symbol == Ten ? 1 :
                cube.Face == Mahjong3D.Clock ? 2 : 0;
            dc.PushTransform(new TranslateTransform(0, scale * .045));
            dc.DrawGeometry(CubeShade, null, outline);
            dc.Pop();
            dc.DrawGeometry(material == 0 ? Ivory : Lefts[material], Edge, outline);
            bool Covered(int dx, int dy) => !Game.IsRemoved(positions.GetValueOrDefault(
                (cube.X + dx, cube.Y + dy, cube.Z), -1));
            bool roof = marked || tilt > .65 || cube.Face >= Mahjong3D.Gold || Covered(sin < 0 ? -1 : 1, 0) &&
                Covered(0, cos < 0 ? -1 : 1);
            Face(dc, -vertical * .5, right, left, Tops[material], roof ? symbol : -1);
            Face(dc, left * .5, right, vertical, Lefts[material], symbol);
            Face(dc, right * .5, -left, vertical, Rights[material], symbol);
            if (active || marked)
            {
                var tint = marked ? Amber : Mint;
                dc.PushOpacity(.23);
                dc.DrawGeometry(null, new Pen(tint, 20), outline);
                dc.Pop();
                dc.DrawGeometry(null, new Pen(tint, 9), outline);
                dc.DrawGeometry(null, new Pen(Brushes.White, 3.5), outline);
            }
            else if ((pressed == cube.Id || hover == cube.Id) && !Game.IsFree(cube.Id))
                dc.DrawGeometry(null, new Pen(UI.Ink("#FF8379"), 5), outline);
            if (veil) dc.Pop();
            dc.Pop();
        }
        DrawArrow(dc, LeftArrow, 1);
        DrawArrow(dc, RightArrow, -1);
        if (Stuck)
        {
            dc.DrawRoundedRectangle(ArrowFill, new Pen(Mint, 3), ShuffleButton, 20, 20);
            var title = new FormattedText(Words[Label.Shuffle], System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 31, Brushes.White, 1);
            dc.DrawText(title, new Point(800 - title.Width / 2, 380 - title.Height / 2));
        }
    }

    private void DrawCombo(DrawingContext dc)
    {
        shownTicks = Game.ComboTicks(Session.Seconds);
        if (shownTicks > 0) comboTimer.Start();
        dc.DrawRoundedRectangle(UI.Ink("#DA291540"), ArrowEdge, new Rect(642, 6, 316, 52), 26, 26);
        var amount = new FormattedText($"×{Game.ComboAt(Session.Seconds)}", System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), 30, Brushes.White, 1);
        dc.DrawText(amount, new Point(663, 31 - amount.Height / 2));
        for (int i = 0; i <= Mahjong3D.ComboSeconds; i++)
            dc.DrawRoundedRectangle(i < shownTicks ? Amber : UI.Ink("#72528E"), null,
                new Rect(720 + 44 * i, 21, 39, 22), 6, 6);
        if (bonusSeconds > 0 && shownTicks > 0)
        {
            var bonus = new FormattedText($"+{bonusSeconds} s", System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), 30, Mint, 1);
            dc.DrawRoundedRectangle(UI.Ink("#DA291540"), null, new Rect(970, 6, 114, 52), 26, 26);
            dc.DrawText(bonus, new Point(1027 - bonus.Width / 2, 31 - bonus.Height / 2));
        }
    }

    private static void Face(DrawingContext dc, Vector center, Vector u, Vector v, Brush material, int symbol)
    {
        if (Math.Abs(Vector.CrossProduct(u, v)) < 1) return;
        dc.PushTransform(new MatrixTransform(u.X / 100, u.Y / 100, v.X / 100, v.Y / 100, center.X, center.Y));
        dc.DrawRoundedRectangle(material, Bevel, FaceBox, 8, 8);
        if (symbol >= 0) dc.DrawDrawing(Symbols[symbol]);
        dc.Pop();
    }

    private static Geometry RoundOutline(Point[] corners, double bevel)
    {
        Point Toward(Point a, Point b) => a + (b - a) * Math.Min(.4, bevel / (b - a).Length);
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(Toward(corners[0], corners[^1]), true, true);
            for (int i = 0; i < corners.Length; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % corners.Length];
                ctx.QuadraticBezierTo(a, Toward(a, b), true, false);
                ctx.LineTo(Toward(b, a), true, false);
            }
        }
        g.Freeze();
        return g;
    }

    private void DrawArrow(DrawingContext dc, Point p, int sign)
    {
        dc.PushTransform(new MatrixTransform(sign, 0, 0, 1, p.X, p.Y));
        dc.PushTransform(new TranslateTransform(0, 9));
        dc.DrawGeometry(UI.Ink("#622C91"), null, Arrow);
        dc.Pop();
        var edge = hoveredArrow == sign ? new Pen(Mint, 4) : ArrowEdge;
        dc.DrawGeometry(hoveredArrow == sign ? Brushes.White : ArrowFill, edge, Arrow);
        dc.Pop();
    }

    private static DrawingGroup MakeSymbol(int face)
    {
        if (face == Ten)
        {
            var number = new FormattedText("10", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), 63, UI.Ink("#783606"), 1);
            var time = new DrawingGroup();
            using (var dc = time.Open())
                dc.DrawText(number, new Point(-number.Width / 2, -number.Height / 2 - 2));
            time.Freeze();
            return time;
        }
        // Each identity has a distinct silhouette as well as a distinct color.
        var (light, dark, path) = face switch
        {
            0 => ("#CC49BD", "#630565", "M0,31 C-9,24 -42,5 -32,-17 C-24,-34 -7,-28 0,-16 C8,-31 25,-34 33,-17 C42,2 14,21 0,31Z"),
            1 => ("#FF5051", "#AB0618", "M0,-35 L27,0 0,35 -27,0Z"),
            2 => ("#23C8DC", "#006672", "M0,-36 L10,-11 36,-10 16,6 23,32 0,17 -23,32 -16,6 -36,-10 -10,-11Z"),
            3 => ("#73CE29", "#005312", "M-24,20 Q-39,-20 30,-34 Q38,32 -19,24 L-31,35 -34,32Z"),
            4 => ("#FFE142", "#D37A00", "M0,-23 A23,23 0 1 1 0,23 A23,23 0 1 1 0,-23Z"),
            Mahjong3D.Gold => ("#FFF982", "#CD6909", "M-34,-9 L-19,-29 H19 L34,-9 L0,31 Z"),
            5 => ("#76C6FF", "#073597", "M0,-36 C7,-19 29,-7 26,9 A26,24 0 0 1 -26,9 C-28,-5 -9,-20 0,-36Z"),
            6 => ("#FFB146", "#B03D09", "M-2,-34 L26,-34 6,-6 26,-6 -18,36 -9,7 -30,7Z"),
            7 => ("#5977F8", "#2B125D", "M15,-32 A31,31 0 1 0 31,12 A26,26 0 0 1 15,-32Z"),
            8 => ("#F799D1", "#A52571", "M0,-18 C-15,-46 -45,-23 -20,-6 C-52,-5 -37,31 -13,14 C-24,45 24,45 13,14 C37,31 52,-5 20,-6 C45,-23 15,-46 0,-18Z"),
            9 => ("#AB71E1", "#55119E", "M-34,-21 L-15,-6 0,-31 15,-6 34,-21 27,23 -27,23Z"),
            10 => ("#3FACE5", "#094294", "M0,-34 L34,27 -34,27Z M0,-8 L-10,13 10,13Z"),
            11 => ("#67DAD1", "#034C3F", "M-6,-30 L30,-23 28,-8 4,-13 4,16 A17,13 0 1 1 -6,4Z"),
            12 => ("#FFCE45", "#C34D0B", "M0,-33 A33,33 0 1 1 0,33 A33,33 0 1 1 0,-33Z M0,-18 A18,18 0 1 1 0,18 A18,18 0 1 1 0,-18Z"),
            13 => ("#D65E65", "#751629", "M-32,-27 Q-13,-29 0,-8 Q13,-29 32,-27 Q39,-6 17,3 Q31,7 25,24 Q12,34 0,10 Q-12,34 -25,24 Q-31,7 -17,3 Q-39,-6 -32,-27Z"),
            14 => ("#62B445", "#086443", "M-12,-32 L12,-32 12,-12 32,-12 32,12 12,12 12,32 -12,32 -12,12 -32,12 -32,-12 -12,-12Z"),
            15 => ("#9484FD", "#401C98", "M-32,26 L-32,-26 0,-9 32,-26 32,26 0,10Z"),
            _ => ("#6AD8FF", "#0B477E", "M-25,-32 L25,-32 Q26,-9 6,0 Q26,9 25,32 L-25,32 Q-26,9 -6,0 Q-26,-9 -25,-32Z")
        };
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            var shape = Geometry.Parse(path);
            Brush shade = UI.Ink(dark);
            if (face == 4)
                for (int ray = 0; ray < 12; ray++)
                {
                    dc.PushTransform(new RotateTransform(30 * ray));
                    dc.DrawGeometry(Blend(light, dark), new Pen(shade, 1), Geometry.Parse("M-4,-23 L0,-38 4,-23Z"));
                    dc.Pop();
                }
            dc.PushTransform(new TranslateTransform(0, 2));
            dc.DrawGeometry(null, new Pen(UI.Ink("#96FFFFFF"), 4), shape);
            dc.Pop();
            dc.DrawGeometry(Blend(light, dark), new Pen(shade, 1.5), shape);
            dc.PushClip(shape);
            dc.DrawEllipse(UI.Ink("#37FFFFFF"), null, new Point(-14, -25), 27, 21);
            if (face is 1 or 2)
                dc.DrawGeometry(UI.Ink("#36000000"), null, Geometry.Parse("M-40,0 L0,0 0,-40 40,-40 0,0 40,0 0,40Z"));
            if (face == 3)
                dc.DrawGeometry(null, new Pen(shade, 2.8), Geometry.Parse("M-25,25 Q-9,0 23,-26"));
            if (face == Mahjong3D.Gold)
                dc.DrawGeometry(null, new Pen(shade, 2.8), Geometry.Parse("M-34,-9 H34 M-19,-29 L0,31 19,-29 M-13,-9 L0,-29 13,-9"));
            if (face == Mahjong3D.Clock)
                dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M-17,-20 L17,-20 0,0 16,23 -16,23 0,0Z"));
            dc.Pop();
        }
        group.Freeze();
        return group;
    }

    private int Hit(Point p)
    {
        if (shownLevel != Game.Level) return -1;
        int front = -1, suggested = -1;
        double nearest = double.MaxValue;
        for (int i = order.Count - 1; i >= 0; i--)
        {
            var (id, center) = order[i];
            if (Game.IsRemoved(id) || !outline.FillContains(new Point(p.X - center.X, p.Y - center.Y))) continue;
            if (Hint == null) return id;
            // Adjacent hinted cubes can overlap at their projected centers.
            if (Suggested(id) && (p - center).LengthSquared < nearest)
            {
                nearest = (p - center).LengthSquared;
                suggested = id;
            }
            if (front < 0) front = id;
        }
        return suggested >= 0 ? suggested : front;
    }

    private void Rotate(int direction)
    {
        originAngle = angle;
        target = (timer.IsEnabled ? target : angle) - direction * Math.PI / 2;
        hover = pressed = -1;
        down = dragging = false;
        if (Animations)
        {
            motion.Restart();
            timer.Start();
        }
        else angle = target;
        Animate();
    }

    public override bool KeyDown(Key key)
    {
        if (key == Key.Enter && Hint is Play pair)
        {
            if (pair == Mahjong3D.Shuffle) { Cancel(); Commit(pair); }
            else Match(pair.From, pair.To);
        }
        else if (key == Key.Escape && selected >= 0) { selected = -1; Animate(); }
        else if (key is Key.A or Key.Left) Rotate(-1);
        else if (key is Key.D or Key.Right) Rotate(1);
        else if (key == Key.S && Stuck) { Cancel(); Commit(Mahjong3D.Shuffle); }
        else return false;
        return true;
    }

    public override void Down(Point p)
    {
        if (Math.Abs((p - LeftArrow).X) <= 94 && Math.Abs((p - LeftArrow).Y) <= 50) { Rotate(-1); return; }
        if (Math.Abs((p - RightArrow).X) <= 94 && Math.Abs((p - RightArrow).Y) <= 50) { Rotate(1); return; }
        if (Stuck && ShuffleButton.Contains(p)) { Cancel(); Commit(Mahjong3D.Shuffle); return; }
        timer.Stop();
        down = true;
        dragging = false;
        pressed = Hit(p);
        anchor = p;
        originAngle = angle;
        originTilt = tilt;
        Animate();
    }

    public override void Move(Point p)
    {
        if (down && (dragging || (p - anchor).Length > 8))
        {
            dragging = true;
            angle = originAngle - (p.X - anchor.X) * Math.PI / 590;
            tilt = Math.Clamp(originTilt + (p.Y - anchor.Y) / 600, .12, .985);
            hover = pressed = -1;
        }
        else
        {
            int next = Hit(p);
            int arrow = Math.Abs((p - LeftArrow).X) <= 94 && Math.Abs((p - LeftArrow).Y) <= 50 ? 1 : Math.Abs((p - RightArrow).X) <= 94 && Math.Abs((p - RightArrow).Y) <= 50 ? -1 : 0;
            if (next == hover && arrow == hoveredArrow) return;
            hover = next;
            hoveredArrow = arrow;
        }
        Animate();
    }

    public override void Up(Point p)
    {
        if (!down) return;
        down = false;
        int id = pressed;
        pressed = -1;
        if (!dragging && id == Hit(p))
        {
            if (id == selected || id == -1) selected = -1;
            else if (Game.CanPair(selected, id))
            {
                Match(selected, id);
                return;
            }
            else if (Game.IsFree(id)) selected = id;
        }
        dragging = false;
        Refresh();
    }

    private void Match(int first, int second)
    {
        int before = Game.TimeLimitSeconds;
        selected = hover = -1;
        Commit(new Play(first, second, (int)Session.Seconds));
        bonusSeconds = Game.TimeLimitSeconds - before;
        Animate();
    }

    public override void Cancel()
    {
        timer.Stop();
        comboTimer.Stop();
        bonusSeconds = 0;
        down = dragging = false;
        selected = hover = pressed = -1;
    }
}
