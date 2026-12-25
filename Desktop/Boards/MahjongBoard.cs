using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolitaireCollection.Core;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed class MahjongBoard : Board
{
    private Mahjong Game => (Mahjong)Round;
    private readonly Rect[] slots;
    private readonly MatrixTransform[] placement;
    private int selected = -1, hover = -1, pressed = -1;
    private readonly DispatcherTimer fade = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private Play lastPair;
    private long matchedAt;

    public MahjongBoard(Session session, Words words) : base(session, words)
    {
        double scale = 734.0 / (110 * Game.Height + 9);
        double x = (1600 - (85 * Game.Width + 6) * scale) / 2;
        slots = Game.Tiles.Select(t => new Rect(x + (85 * t.X - 6 * t.Z) * scale,
            13 + (110 * t.Y - 9 * t.Z) * scale, 90 * scale, 118 * scale)).ToArray();
        placement = slots.Select(r => new MatrixTransform(scale, 0, 0, scale, r.X, r.Y)).ToArray();
        fade.Tick += (_, _) =>
        {
            if (Environment.TickCount64 - matchedAt >= 160) fade.Stop();
            Animate();
        };
    }

    public override string Status => !Game.IsWon && Game.Matches == 0 ? Words[Label.ShuffleHint] :
        $"{Words[Label.Remaining]}  {Game.Remaining}   ·   {Words[Label.Matches]}  {Game.Matches}";
    public override IEnumerable<BoardTool> Tools =>
        [new BoardTool(Label.Shuffle, Shuffle, !Game.IsWon && Game.Matches == 0, !Game.IsWon)];

    private void Shuffle()
    {
        Cancel();
        Commit(Mahjong.Shuffle);
    }

    public override void Draw(DrawingContext dc)
    {
        foreach (var tile in Game.Tiles)
        {
            int id = tile.Id;
            bool removed = Game.IsRemoved(id);
            if (removed && (!fade.IsEnabled || id != lastPair.From && id != lastPair.To)) continue;
            dc.PushTransform(placement[id]);
            if (removed) dc.PushOpacity(Math.Max(0, 1 - (Environment.TickCount64 - matchedAt) / 160d));
            dc.DrawDrawing(Base);
            dc.DrawDrawing(tile.Face == 2 && Words.Active != Language.English ? West : Faces[tile.Face]);
            if (removed) dc.Pop();
            else if (!Game.IsFree(id)) dc.DrawDrawing(pressed == id || hover == id ? Blocked : Shade);
            else if (id == selected || id == pressed ||
                id == hover && Game.CanPair(pressed >= 0 ? pressed : selected, id)) dc.DrawDrawing(Selected);
            else if (Hint is Play hint && (hint.From == id || hint.To == id)) dc.DrawDrawing(Suggested);
            else if (id == hover || Game.CanPair(selected, id)) dc.DrawDrawing(Over);
            dc.Pop();
        }
    }

    private int Hit(Point p)
    {
        // The last tile painted occupies the top of a stack, including its exposed edge.
        for (int id = slots.Length - 1; id >= 0; id--)
            if (!Game.IsRemoved(id) && slots[id].Contains(p)) return id;
        return -1;
    }

    public override void Move(Point p)
    {
        int next = Hit(p);
        if (next == hover) return;
        hover = next;
        Animate();
    }

    public override void Down(Point p)
    {
        pressed = hover = Hit(p);
        Animate();
    }

    private void Pick(int id)
    {
        if (id == selected || id == -1) selected = -1;
        else if (Game.CanPair(selected, id))
        {
            lastPair = new Play(selected, id);
            Cancel();
            if (Commit(lastPair) && Animations)
            {
                matchedAt = Environment.TickCount64;
                fade.Start();
            }
            return;
        }
        else if (Game.IsFree(id)) selected = id;
        Animate();
    }

    public override void Up(Point p)
    {
        int from = pressed;
        pressed = -1;
        hover = Hit(p);
        if (from != hover && Game.CanPair(from, hover)) selected = from;
        else if (from != hover) { Animate(); return; }
        Pick(hover);
    }

    public override void Cancel()
    {
        fade.Stop();
        selected = hover = pressed = -1;
    }

    public override bool KeyDown(Key key)
    {
        if (key == Key.Escape && selected >= 0) { Cancel(); Animate(); return true; }
        if (key == Key.Enter && Hint is Play pair)
        {
            if (pair == Mahjong.Shuffle) Shuffle();
            else { selected = pair.From; Pick(pair.To); }
            return true;
        }
        if (key is Key.Space or Key.Enter && Game.IsFree(hover)) { Pick(hover); return true; }
        if (key is not (Key.Up or Key.Down or Key.Left or Key.Right)) return false;
        var free = Game.Tiles.Select(t => t.Id).Where(Game.IsFree);
        if (!Game.IsFree(hover)) hover = free.FirstOrDefault(-1);
        else
        {
            Point from = slots[hover].TopLeft;
            Vector direction = key switch
            {
                Key.Up => new(0, -1), Key.Down => new(0, 1), Key.Left => new(-1, 0), _ => new(1, 0)
            };
            hover = free.Select(i => (Id: i, Delta: slots[i].TopLeft - from))
                .Where(e => e.Delta * direction > 10)
                .OrderBy(e => e.Delta.Length + 2 * Math.Abs(Vector.CrossProduct(e.Delta, direction)))
                .Select(e => e.Id).FirstOrDefault(hover);
        }
        Refresh();
        return true;
    }

    // Frozen, resolution-independent drawings. Each tile shares its ivory body and face.
    private static readonly Brush Ink = ColorOf(0x102942), Red = ColorOf(0xBE1927), Blue = ColorOf(0x0C4487),
        Green = ColorOf(0x007450), Gold = ColorOf(0xE79719), Paper = ColorOf(0xFFF6D9);
    private static readonly Rect Front = new(0, 0, 84, 109);
    private static readonly DrawingGroup Base = Picture(dc =>
    {
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(95, 4, 16, 29)), null,
            new Rect(4, 7, 89, 115), 8, 8);
        dc.DrawGeometry(Blend(0x1AA37D, 0x005B45, 28), new Pen(ColorOf(0x06352E), 1.8),
            Geometry.Parse("M0,8 Q0,0 8,0 H77 Q81,0 83,4 L89,13 Q90,15 90,18 V111 Q90,118 82,118 H13 Q9,118 6,114 L1,106 Z"));
        dc.DrawGeometry(Blend(0xEBDDB6, 0xAE8347, 40), null,
            Geometry.Parse("M1,6 H83 L87,12 V106 Q87,114 79,114 H10 Q6,114 3,109 L1,106 Z"));
        dc.DrawRoundedRectangle(Blend(0xFFFFF8, 0xD5B579, 63), new Pen(ColorOf(0x6E613D), 1.4), Front, 7, 7);
        dc.DrawRoundedRectangle(Blend(0xFFFFFC, 0xFFF2DF, 63), new Pen(ColorOf(0xFFFFF6), 1.6),
            new Rect(3, 3, 78, 102), 5, 5);
    });
    private static readonly DrawingGroup Shade = Picture(dc =>
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(48, 29, 34, 47)), null, Front, 7, 7));
    private static readonly DrawingGroup Selected = Rim(0x00BF87), Suggested = Rim(0xFF9F00),
        Over = Rim(0x38B1F8), Blocked = Rim(0xE05236);

    private static SolidColorBrush ColorOf(uint rgb) =>
        new(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
    private static LinearGradientBrush Blend(uint a, uint b, double angle) =>
        new(ColorOf(a).Color, ColorOf(b).Color, angle);
    private static DrawingGroup Picture(Action<DrawingContext> paint)
    {
        var picture = new DrawingGroup();
        using (var dc = picture.Open()) paint(dc);
        picture.Freeze();
        return picture;
    }
    private static DrawingGroup Rim(uint color) => Picture(dc =>
    {
        var edge = ColorOf(color);
        var tint = edge.Clone();
        tint.Opacity = .19;
        dc.DrawRoundedRectangle(tint, new Pen(edge, 6), new Rect(2, 2, 80, 105), 6, 6);
        dc.DrawRoundedRectangle(null, new Pen(Brushes.White, 1.5), new Rect(5, 5, 74, 99), 4, 4);
    });

    private static void Stroke(DrawingContext dc, Brush brush, double width, string path) =>
        dc.DrawGeometry(null, new Pen(brush, width) { StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, Geometry.Parse(path));
    private static void Fill(DrawingContext dc, Brush brush, string path) =>
        dc.DrawGeometry(brush, null, Geometry.Parse(path));

    // Winds, dragons and numerals are pen strokes, so a Chinese font pack is unnecessary.
    private static readonly string[] Honors =
    [
        "M15,21 H69 M42,13 V80 M21,32 H63 V55 H21 Z M21,43 H63 M40,55 Q29,69 12,76 M44,55 Q56,70 72,75",
        "M14,21 H70 M42,12 V32 M19,79 V32 H65 V78 L57,76 M30,41 L35,49 M53,41 L48,49 M28,51 H56 M27,62 H57 M42,51 V77",
        "M13,18 H71 M18,77 V35 H66 V77 Z M34,18 V40 Q34,55 23,62 M49,18 V53 Q49,59 59,58",
        "M13,35 H32 M32,15 V78 M12,71 L32,60 M51,15 V69 Q51,77 61,76 H67 Q72,76 73,63 M52,46 Q63,40 70,29",
        "M15,28 H69 V62 H15 Z M42,12 V82",
        "M16,17 H37 Q31,32 12,40 M14,24 L23,30 M44,14 Q56,34 72,38 M57,14 L50,21 M67,21 L59,29 M21,41 H36 V53 H20 L17,63 H36 Q35,80 25,79 M51,42 H62 V50 L69,51 M45,53 L51,43 M46,59 H65 Q60,72 41,80 M47,59 Q52,71 70,79"
    ];
    private static readonly string[] Numerals =
    [
        "M21,27 L63,25", "M27,19 H57 M20,35 H64", "M24,15 H60 M28,26 H56 M20,38 H64",
        "M23,15 H61 V39 H23 Z M36,15 Q36,28 29,32 M48,15 V28 H56",
        "M24,14 H60 M40,14 L34,38 M28,24 H55 V38 M21,38 H63",
        "M39,12 L45,18 M22,22 H62 M35,29 L25,39 M49,29 L60,39",
        "M21,27 L62,20 M38,12 V33 Q38,39 46,39 H56 Q61,39 62,32",
        "M35,17 Q32,30 21,39 M47,14 Q51,31 63,39",
        "M24,21 H53 L51,34 Q51,39 56,39 H63 L65,33 M37,12 Q38,34 20,40"
    ];
    private static readonly Point[][] Positions =
    [
        [], [new(42,49)], [new(42,28),new(42,68)], [new(22,23),new(42,48),new(62,73)],
        [new(26,28),new(58,28),new(26,68),new(58,68)],
        [new(23,24),new(61,24),new(42,47),new(23,70),new(61,70)],
        [new(26,22),new(58,22),new(26,47),new(58,47),new(26,72),new(58,72)],
        [new(22,18),new(42,27),new(62,36),new(27,54),new(57,54),new(27,76),new(57,76)],
        [new(26,17),new(58,17),new(26,37),new(58,37),new(26,57),new(58,57),new(26,77),new(58,77)],
        [new(22,23),new(42,23),new(62,23),new(22,48),new(42,48),new(62,48),new(22,73),new(42,73),new(62,73)]
    ];
    private static readonly DrawingGroup[] Faces = Enumerable.Range(0, 42)
        .Select(face => Picture(dc => Face(dc, face))).ToArray();
    private static readonly DrawingGroup West = Picture(dc => Face(dc, 2, "O"));

    private static void Face(DrawingContext dc, int face, string? wind = null)
    {
        if (face >= 34)
            dc.DrawRoundedRectangle(face < 38 ? Blend(0xD4FFDA, 0x6CE1A7, 60) : Blend(0xCDF5FF, 0x70CCFF, 60),
                null, new Rect(2, 2, 80, 105), 6, 6);
        dc.PushTransform(new TranslateTransform(0, 8));
        if (face < 6)
            Stroke(dc, face < 4 ? Ink : face == 4 ? Red : Green, face == 4 ? 8 : face == 5 ? 4.5 : 5.5, Honors[face]);
        else if (face == 6)
        {
            dc.DrawRoundedRectangle(Paper, new Pen(Blue, 5), new Rect(17, 15, 50, 64), 3, 3);
            dc.DrawRectangle(null, new Pen(Blue, 2), new Rect(23, 21, 38, 52));
            Stroke(dc, Blue, 3, "M17,27 H29 V15 M55,15 V27 H67 M17,67 H29 V79 M55,79 V67 H67");
        }
        else if (face < 16)
        {
            Stroke(dc, Ink, 4.5, Numerals[face - 7]);
            Stroke(dc, Red, 3.8, "M19,49 H65 M32,45 V53 M52,45 V53 M25,56 H59 V69 H25 Z M25,62 H59 M42,56 V81 M20,85 V74 H64 V83 L58,84 M31,81 H52 L50,78");
        }
        else if (face == 16) Sparrow(dc);
        else if (face < 34) Pips(dc, face < 25, (face - 7) % 9 + 1);
        else Botanical(dc, face);
        dc.Pop();

        if (face is >= 4 and < 7) return;
        string rank = face < 4 ? wind ?? "ESWN"[face].ToString() :
            (face < 34 ? (face - 7) % 9 + 1 : (face - 34) % 4 + 1).ToString(CultureInfo.InvariantCulture);
        Brush ink = face < 16 ? Ink : face < 25 ? Green : face < 34 ? Blue : face < 38 ? Red : Blue;
        var number = new FormattedText(rank, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            15, ink, 1);
        dc.DrawText(number, new Point(6, 3));
    }

    private static void Pips(DrawingContext dc, bool bamboo, int rank)
    {
        double r = rank switch { 1 => 29, 2 => 15, 3 or 4 => 12.5, 5 => 11, 6 => 10, 7 => 9, _ => 8.5 };
        for (int i = 0; i < rank; i++)
        {
            Point at = Positions[rank][i];
            Brush ink = rank switch
            {
                1 => Green, 2 => i == 0 ? Green : Blue, 3 => i == 1 ? Red : Green,
                4 => i is 0 or 3 ? Blue : Green, 5 => i == 2 ? Red : Green,
                6 => i < 2 ? Green : Red, 7 => i < 3 ? Green : Red,
                8 => Blue, _ => i < 3 ? Green : i < 6 ? Red : Blue
            };
            if (bamboo)
            {
                dc.PushTransform(new MatrixTransform(r / 10, 0, 0, r / 10, at.X, at.Y));
                dc.DrawRoundedRectangle(ink, new Pen(Ink, 1), new Rect(-4, -10, 8, 20), 2.5, 2.5);
                Stroke(dc, ink, 3.4, "M-5,-8 H5 M-5,0 H5 M-5,8 H5");
                Stroke(dc, Paper, 1.4, "M-1.6,-7 V-2 M-1.6,2 V7 M-3,0 H3");
                dc.Pop();
            }
            else
            {
                dc.DrawEllipse(ink, null, at, r, r);
                dc.DrawEllipse(Paper, null, at, r * .68, r * .68);
                dc.DrawEllipse(rank == 1 ? Blue : ink, null, at, r * .47, r * .47);
                if (rank != 1) continue;
                for (int a = 0; a < 16; a++)
                {
                    double angle = a * Math.PI / 8;
                    dc.DrawEllipse(Paper, null, at + new Vector(24 * Math.Cos(angle), 24 * Math.Sin(angle)), 2, 2);
                }
                dc.DrawEllipse(Red, new Pen(Paper, 2), at, 8, 8);
            }
        }
    }

    private static void Sparrow(DrawingContext dc)
    {
        Stroke(dc, Green, 4, "M16,71 L57,62 M35,56 L32,68 M42,57 L43,65");
        Fill(dc, Blue, "M40,39 Q60,46 72,84 L57,72 L50,79 L45,61 Z");
        Fill(dc, Green, "M22,30 Q17,14 32,13 C50,12 40,28 51,36 L62,54 Q13,70 22,30 Z");
        Fill(dc, Red, "M23,29 Q27,45 45,58 Q19,65 22,32 Z M22,23 L10,29 L23,31 Z");
        Fill(dc, Gold, "M32,32 Q57,32 61,57 Q32,52 32,32 Z");
        Stroke(dc, Green, 2.7, "M38,37 L52,49 M45,37 L56,49");
        dc.DrawEllipse(Ink, new Pen(Paper, 2), new Point(29, 22), 3, 3);
    }

    private static void Botanical(DrawingContext dc, int face)
    {
        if (face < 38)
        {
            Stroke(dc, Green, 3, "M38,82 Q60,64 45,40");
            Fill(dc, Green, "M47,68 Q20,69 18,49 Q41,49 47,68 Z M43,77 Q65,54 73,57 Q69,76 43,77 Z");
            Brush petal = face switch { 34 => Red, 35 => ColorOf(0x9445A3), 36 => Gold, _ => Blue };
            int count = face switch { 34 => 5, 35 => 6, 36 => 11, _ => 8 };
            for (int i = 0; i < count; i++)
            {
                dc.PushTransform(new RotateTransform(i * 360.0 / count, 44, 34));
                dc.DrawEllipse(petal, new Pen(Paper, 1.1), new Point(44, 21), 53.0 / count, 11);
                dc.Pop();
            }
            dc.DrawEllipse(Gold, new Pen(Paper, 1.5), new Point(44, 34), 7, 7);
            return;
        }
        // Seasons share a blue landscape mark, flowers share a red corner number.
        Stroke(dc, Blue, 3.4, "M14,75 Q25,68 36,75 T58,75 Q64,71 70,75 M21,82 Q30,78 40,82 T62,82");
        if (face == 38)
        {
            Fill(dc, Green, "M42,50 C22,51 14,37 14,23 C32,25 44,32 42,50 Z M42,44 Q42,16 69,14 Q72,41 42,44 Z");
            Stroke(dc, Green, 4, "M42,63 V39");
        }
        else if (face == 39)
            dc.DrawEllipse(Gold, new Pen(Red, 3), new Point(42, 40), 20, 20);
        else if (face == 40)
            Fill(dc, Red, "M42,11 L49,26 58,20 55,36 70,30 66,42 73,47 50,54 54,61 44,59 44,68 40,68 40,59 29,61 33,54 11,47 18,41 14,30 30,36 26,20 36,26 Z");
        for (int i = 0; face is 39 or 41 && i < (face == 39 ? 12 : 6); i++)
        {
            dc.PushTransform(new RotateTransform(i * (face == 39 ? 30 : 60), 42, 40));
            if (face == 39) Stroke(dc, Gold, 3, "M42,10 V15");
            else Stroke(dc, Blue, 3.5, "M42,12 V40 M34,18 L42,25 50,18");
            dc.Pop();
        }
    }
}
