using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolitaireCollection.Core;

namespace SolitaireCollection.Desktop;

internal sealed class BlocksBoard : Board
{
    private const int Left = 209, Top = 29;
    private int N => Game.Size;
    private double Cell => Field.Width / N;
    private static readonly Rect Field = new(Left, Top, 702, 702);
    private static readonly Rect Gravity = new(988, 650, 414, 87);
    private static readonly Brush Shadow = UI.Ink("#76000B27"), Rim = UI.Ink("#B1D7EA"),
        Mint = UI.Ink("#66FFBC"), Gold = UI.Ink("#FFE48C"), Bad = UI.Ink("#FF6880"),
        Recess = UI.Ink("#18212C"), Well = Fade("#303943", "#414955"), Edge = UI.Ink("#47596F"),
        Dark = UI.Ink("#233950"), Slate = UI.Ink("#C8E1ED"), Gleam = UI.Ink("#68FFFFFF");
    private static readonly Brush Frame = Fade("#A2C0D4", "#446079"), Tray = Fade("#38516C", "#1A2D48"), Over = Fade("#226AB3", "#103D7B"),
        Ready = Fade("#A2FFCE", "#4CE7A5");
    private static readonly Drawing[] Tiles =
    [
        Stone(3), Stone(2), Stone(1), new DrawingGroup(),
        Block("#FFD5A5", "#FA994A", "#A55626", "M20,39 H60 M29,27 L18,39 29,51 M51,27 L62,39 51,51"),
        Block("#E1FF95", "#97D751", "#497D23", "M19,21 H34 V35 Z M61,21 H46 V35 Z M19,55 H34 V41 Z M61,55 H46 V41 Z"),
        Block("#ADF7FF", "#4BC7E1", "#136682", "M18,24 L40,54 62,24 Z M33,31 H47 L40,41 Z"),
        Block("#FFF8A6", "#F8C450", "#AE7118", "M20,50 L40,23 60,50 M29,53 L40,39 51,53"),
        Block("#FFBCC3", "#FF778A", "#9E314C", "M40,20 L61,38 40,56 19,38 Z M40,30 L49,38 40,46 31,38 Z"),
        Block("#E2CCFF", "#B38AED", "#6F43A4", "M20,20 V45 H46 V32 H32 M60,56 V32 H52 M27,55 H50")
    ];
    private static readonly Drawing Jewel = Diamond();
    private static readonly Drawing ClassicField = Picture(DrawClassicField);
    private static readonly Brush ClassicTray = Fade("#23598D", "#0B1C41");
    private static readonly Brush Halo = new RadialGradientBrush(UI.ColorOf("#EB4BCBFF"), UI.ColorOf("#000A6EFF"));
    private Blocks Game => (Blocks)Round;
    private int selected = -1, pressed = -1, pressedCell = -1;
    private bool dragging, gravityDown;
    private Point current = new(-900, -900), start;
    private Vector grip;
    private readonly record struct Motion(int From, int To, int Color, bool Gem);
    private readonly List<Motion> moving = [];
    private readonly Stopwatch watch = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private int fallTime;

    public BlocksBoard(Session session, Words words) : base(session, words)
    {
        timer.Tick += (_, _) =>
        {
            if (watch.ElapsedMilliseconds < fallTime + 190) { Animate(); return; }
            EndMotion();
            Refresh();
        };
    }

    public override string Status => (Game.GemGoal > 0 ?
        $"{Words[Label.Target]}  ◆ {Math.Min(Game.Collected, Game.GemGoal)} / {Game.GemGoal}   ·   " : "") +
        $"{Words[Label.Lines]}  {Game.Lines}" +
        (Game.LineGoal > 0 ? $" / {Game.LineGoal}" : "") +
        (Game.Streak > 1 ? $"   ·   {Words[Label.Streak]}  {Game.Streak}" : "");
    public override bool Busy => watch.IsRunning;

    private static Brush Fade(string top, string bottom) =>
        new LinearGradientBrush(UI.ColorOf(top), UI.ColorOf(bottom), 90);

    private static void Center(DrawingContext dc, string text, double x, double y, double size, Brush ink)
    {
        var glyph = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI Bold"), size, ink, 1);
        dc.DrawText(glyph, new Point(x - glyph.Width / 2, y - glyph.Height / 2 - .04 * size));
    }

    // One cached vector drawing per tile or stone, shared by the rack and playfield.
    private static Drawing Picture(Action<DrawingContext> draw)
    {
        var image = new DrawingGroup();
        using (var dc = image.Open()) draw(dc);
        image.Freeze();
        return image;
    }

    private static Drawing Block(string light, string main, string shade, string carving) => Picture(dc =>
    {
        dc.DrawRoundedRectangle(UI.Ink(shade), new Pen(Shadow, 2), new Rect(2, 3, 76, 75), 10, 10);
        dc.DrawRoundedRectangle(Fade(light, main), null, new Rect(2, 1, 76, 72), 10, 10);
        dc.DrawGeometry(UI.Ink("#49FFFFFF"), null, Geometry.Parse("M6,5 Q8,2 14,2 H66 Q73,2 75,6 L65,15 H15Z"));
        dc.DrawGeometry(UI.Ink("#42FFFFFF"), null, Geometry.Parse("M4,7 L13,15 V59 L4,67Z"));
        dc.DrawGeometry(UI.Ink("#2E250051"), null, Geometry.Parse("M76,8 L66,16 V58 L76,67Z"));
        dc.DrawGeometry(UI.Ink("#34050A39"), null, Geometry.Parse("M5,68 L15,58 H65 L75,68 Q73,73 66,73 H14 Q7,73 5,68Z"));
        dc.DrawRoundedRectangle(Fade(light, main), new Pen(Gleam, .9), new Rect(12, 11, 56, 50), 6, 6);
        var glyph = Geometry.Parse(carving);
        dc.PushTransform(new TranslateTransform(0, 2));
        dc.DrawGeometry(null, new Pen(Gleam, 4), glyph);
        dc.Pop();
        dc.PushOpacity(.58);
        dc.DrawGeometry(null, new Pen(UI.Ink(shade), 4) { LineJoin = PenLineJoin.Round }, glyph);
        dc.Pop();
        dc.DrawGeometry(null, new Pen(UI.Ink("#D3FFFFFF"), 2.4), Geometry.Parse("M8,18 V13 Q8,6 16,6 H30"));
    });

    private static Drawing Stone(int strength) => Picture(dc =>
    {
        dc.DrawGeometry(Fade("#D6E4F3", "#536580"), new Pen(Shadow, 2),
            Geometry.Parse("M4,15 L16,3 H63 L76,15 78,63 65,77 16,76 2,64Z"));
        dc.DrawGeometry(Fade("#798BA3", "#374E6F"), new Pen(Dark, 1.4),
            Geometry.Parse("M12,20 L21,12 H59 L68,21 69,56 57,67 21,67 11,57Z"));
        if (strength < 3)
            dc.DrawGeometry(null, new Pen(Dark, 3), Geometry.Parse("M4,21 L17,29 13,36 23,43 M71,70 L60,57 63,49 57,46"));
        if (strength == 1)
            dc.DrawGeometry(null, new Pen(Dark, 3), Geometry.Parse("M60,4 L54,17 58,21 52,29 M23,75 L22,61 30,58"));
        Center(dc, strength.ToString(), 40, 42, 42, Recess);
        Center(dc, strength.ToString(), 40, 39, 42, Brushes.White);
    });

    private static Drawing Diamond() => Picture(dc =>
    {
        dc.DrawEllipse(Dark, new Pen(Shadow, 3), new Point(40, 40), 22, 22);
        dc.DrawEllipse(Fade("#D9FFFF", "#39C7FC"), new Pen(Brushes.White, 2), new Point(40, 38), 20, 20);
        void Facet(string color, string shape) => dc.DrawGeometry(UI.Ink(color), null, Geometry.Parse(shape));
        Facet("#1669F8", "M40,20 L53,25 58,38 53,51 40,56 27,51 22,38 27,25Z");
        Facet("#7CFAFF", "M40,20 L52,25 47,31 34,31 27,25Z");
        Facet("#00C3FF", "M27,25 L34,31 33,44 22,38Z M53,25 L58,38 47,44 47,31Z");
        Facet("#0934C4", "M22,38 L33,44 40,56 27,51Z M58,38 L53,51 40,56 47,44Z");
        Facet("#5DE7FF", "M40,28 L50,37 40,48 30,37Z");
        Facet("#C0FFFF", "M40,28 L50,37 30,37Z");
        Facet("#FFFFFF", "M29,17 L31,25 39,27 31,29 29,37 27,29 19,27 27,25Z");
    });

    private static void Paint(DrawingContext dc, Point p, double size, int color, bool gem)
    {
        dc.PushTransform(new MatrixTransform(size / 80, 0, 0, size / 80, p.X, p.Y));
        if (color != 0) dc.DrawDrawing(Tiles[color + 3]);
        if (gem) dc.DrawDrawing(Jewel);
        dc.Pop();
    }

    private Point At(int index) => new(Left + index % N * Cell, Top + index / N * Cell);
    private Rect TrayBox(int i) => Game.Next == null ? new(988, 18 + i * 182, 414, 166) :
        new(988, 122 + i * 150, 414, 136);
    private int HitCell(Point p) => p.X < Left || p.X >= Field.Right || p.Y < Top || p.Y >= Field.Bottom
        ? -1 : (int)((p.Y - Top) / Cell) * N + (int)((p.X - Left) / Cell);
    private int HitTray(Point p) => Enumerable.Range(0, 3).FirstOrDefault(i =>
        Game.Slot(i) != null && TrayBox(i).Contains(p), -1);

    private (Point Start, double Size) TrayPosition(int slot, Blocks.Piece piece)
    {
        var area = TrayBox(slot);
        double step = Math.Min(63, Math.Min((area.Height - 22) / piece.Height, 296d / piece.Width));
        return (new Point(area.X + (area.Width - piece.Width * step) / 2,
            area.Y + (area.Height - piece.Height * step) / 2), step);
    }

    private static void Shape(DrawingContext dc, Blocks.Piece piece, Point origin, double step, Brush? outline = null)
    {
        for (int i = 0; i < piece.Cells.Count; i++)
        {
            int offset = piece.Cells[i];
            var p = origin + new Vector(offset % piece.Stride * step, offset / piece.Stride * step);
            Paint(dc, p, step, piece.Color, i == piece.GemIndex);
            if (outline != null)
                dc.DrawRoundedRectangle(outline == Bad ? UI.Ink("#A3D1023E") : null, new Pen(outline, 3.5),
                    new Rect(p.X + 2, p.Y + 2, step - 4, step - 4), 9, 9);
        }
    }

    private void HighlightLines(DrawingContext dc, Play action)
    {
        var (rows, columns) = Game.PreviewLines(action);
        if ((rows | columns) == 0) return;
        var light = UI.Ink("#4DFFE66D");
        var edge = new Pen(Gold, 3);
        for (int i = 0; i < N; i++)
        {
            if ((rows & (1 << i)) != 0)
                dc.DrawRoundedRectangle(light, edge, new Rect(Left, Top + i * Cell, Field.Width, Cell), 7, 7);
            if ((columns & (1 << i)) != 0)
                dc.DrawRoundedRectangle(light, edge, new Rect(Left + i * Cell, Top, Cell, Field.Height), 7, 7);
        }
    }

    private static void DrawClassicField(DrawingContext dc)
    {
        var frame = Rect.Inflate(Field, 18, 18);
        dc.DrawRoundedRectangle(Shadow, null, Rect.Offset(frame, 0, 7), 24, 24);
        dc.DrawRoundedRectangle(Fade("#D9E5E8", "#516D81"), new Pen(UI.Ink("#304C69"), 3), frame, 24, 24);
        dc.DrawRoundedRectangle(Fade("#48667B", "#C2DADC"), new Pen(Gleam, 2), Rect.Inflate(Field, 9, 9), 12, 12);
        for (int i = 1; i < 10; i++)
        {
            double offset = Field.Width * i / 10;
            foreach (int side in new[] { -1, 1 })
            {
                var cut = new Pen(Shadow, 2.5);
                var x = side < 0 ? Field.Left : Field.Right;
                var y = side < 0 ? Field.Top : Field.Bottom;
                dc.DrawLine(cut, new Point(x + 18 * side, Top + offset), new Point(x + 8 * side, Top + offset + 2));
                dc.DrawLine(cut, new Point(Left + offset, y + 18 * side), new Point(Left + offset - 2, y + 8 * side));
            }
        }
        dc.DrawRoundedRectangle(UI.Ink("#061127"), new Pen(Shadow, 4), Rect.Inflate(Field, 3, 3), 9, 9);
        var well = Fade("#0B203E", "#1D4169");
        var bevel = new Pen(Fade("#03152C", "#417299"), 1.7);
        double step = Field.Width / 10;
        for (int i = 0; i < 100; i++)
            dc.DrawRoundedRectangle(well, bevel, new Rect(Left + i % 10 * step + 2,
                Top + i / 10 * step + 2, step - 4, step - 4), 7, 7);
    }

    public override void Draw(DrawingContext dc)
    {
        if (Game.Next != null) dc.DrawDrawing(ClassicField);
        else
        {
            var frame = Rect.Inflate(Field, 12, 12);
            dc.DrawRoundedRectangle(Shadow, null, Rect.Offset(frame, 0, 7), 20, 20);
            dc.DrawRoundedRectangle(Frame, new Pen(Rim, 2), frame, 20, 20);
            dc.DrawRoundedRectangle(Recess, new Pen(Shadow, 3), Rect.Inflate(Field, 3, 3), 9, 9);
        }
        for (int i = 0; i < N * N; i++)
        {
            var p = At(i);
            if (Game.Next == null)
                dc.DrawRoundedRectangle(Well, new Pen(Edge, 1.4), new Rect(p.X + 2, p.Y + 2, Cell - 4, Cell - 4), 5, 5);
            if (Game.Grid[i] != 0 && (!Busy || watch.ElapsedMilliseconds >= fallTime))
                Paint(dc, p, Cell, Game.Grid[i], Game.Gems[i]);
        }
        DrawRack(dc);
        if (Busy) { DrawMotion(dc); return; }
        bool preview = selected >= 0 && (dragging || HitCell(current) >= 0);
        if (!preview && Hint is Play hint && Game.Slot(hint.From) is Blocks.Piece suggestion)
        {
            dc.PushOpacity(.78);
            Shape(dc, suggestion, At(hint.To), Cell, Gold);
            dc.Pop();
            HighlightLines(dc, hint);
        }
        if (!preview || Game.Slot(selected) is not Blocks.Piece piece) return;
        if (dragging && !Field.Contains(current))
        {
            dc.PushOpacity(.85);
            Shape(dc, piece, current - grip * Cell, Cell);
            dc.Pop();
            return;
        }
        var (origin, action) = Target(current);
        bool valid = Game.CanPlay(action);
        dc.PushClip(new RectangleGeometry(Field));
        dc.PushOpacity(valid ? .82 : .68);
        Shape(dc, piece, origin, Cell, valid ? Mint : Bad);
        dc.Pop();
        if (valid) HighlightLines(dc, action);
        int cell = HitCell(current);
        if (!valid && cell >= 0)
        {
            var center = At(cell) + new Vector(Cell / 2, Cell / 2);
            dc.DrawEllipse(Bad, new Pen(Brushes.White, 2), center, 15, 15);
            var stroke = new Pen(Brushes.White, 3.5);
            dc.DrawLine(stroke, center - new Vector(6, 6), center + new Vector(6, 6));
            dc.DrawLine(stroke, center - new Vector(-6, 6), center + new Vector(-6, 6));
        }
        dc.Pop();
    }

    private void DrawRack(DrawingContext dc)
    {
        if (Game.Next is Blocks.Piece next)
        {
            dc.DrawRoundedRectangle(Shadow, null, new Rect(980, 10, 430, 743), 24, 24);
            dc.DrawRoundedRectangle(Fade("#50799D", "#153050"), new Pen(Rim, 2), new Rect(980, 6, 430, 739), 24, 24);
            dc.DrawRoundedRectangle(UI.Ink("#092348"), new Pen(UI.Ink("#64CBFF"), 3), new Rect(988, 14, 414, 94), 17, 17);
            dc.DrawEllipse(Halo, null, new Point(1283, 61), 114, 47);
            Center(dc, Words[Label.Next], 1087, 61, 26, Slate);
            double step = Math.Min(38, 78d / next.Height);
            Shape(dc, next, new Point(1283 - next.Width * step / 2, 61 - next.Height * step / 2), step);
        }
        for (int i = 0; i < 3; i++)
        {
            var rect = TrayBox(i);
            bool active = selected == i || pressed == i, over = rect.Contains(current);
            var piece = Game.Slot(i);
            var border = active ? Mint : Hint?.From == i ? Gold : piece == null ? Edge : Rim;
            dc.DrawRoundedRectangle(Shadow, null, Rect.Offset(rect, 0, 5), 17, 17);
            dc.DrawRoundedRectangle(piece == null ? Recess : active || over ? Over : Game.Next != null ? ClassicTray : Tray,
                new Pen(border, active || border == Gold ? 3.5 : 1.8), rect, 17, 17);
            Center(dc, (i + 1).ToString(), rect.X + 29, rect.Y + 28, 22, active ? Mint : Slate);
            if (piece == null) continue;
            var (corner, step) = TrayPosition(i, piece);
            if (dragging && active) dc.PushOpacity(.22);
            Shape(dc, piece, corner, step);
            if (dragging && active) dc.Pop();
        }

        dc.DrawRoundedRectangle(Dark, new Pen(Frame, 2), new Rect(988, 570, 414, 64), 17, 17);
        for (int i = 0; i < Blocks.PowerCost; i++)
        {
            var p = new Point(1033 + i * 61, 601);
            dc.DrawEllipse(Recess, new Pen(Rim, 1.6), p, 22, 22);
            if (i < Game.Power) Paint(dc, p - new Vector(38, 38), 76, 0, true);
        }
        if (Game.Next != null && Game.Streak > 0)
        {
            dc.DrawRoundedRectangle(Fade("#FFC344", "#FF8D23"), new Pen(Gold, 2), new Rect(1305, 579, 84, 46), 15, 15);
            Center(dc, $"{Game.Multiplier}×", 1347, 601, 30, UI.Navy);
        }
        else Center(dc, $"{Game.Power} / {Blocks.PowerCost}", 1350, 600, 27, Brushes.White);
        bool ready = Game.CanGravity;
        var ink = ready ? UI.Navy : Slate;
        var stroke = Hint?.From == -1 ? Gold : ready && Gravity.Contains(current) ? Brushes.White : ready ? Mint : Edge;
        dc.DrawRoundedRectangle(Shadow, null, Rect.Offset(Gravity, 0, 5), 18, 18);
        dc.DrawRoundedRectangle(ready ? Ready : Dark, new Pen(stroke, 3), Gravity, 18, 18);
        dc.DrawGeometry(null, new Pen(ink, 4) { LineJoin = PenLineJoin.Round },
            Geometry.Parse("M1096,674 V703 M1083,691 L1096,704 1109,691 M1078,713 H1114"));
        Center(dc, Words[Label.Gravity], 1214, 692, 33, ink);
    }

    private (Point Origin, Play Action) Target(Point p)
    {
        if (!dragging)
        {
            int cell = HitCell(p);
            return (At(cell), new(selected, cell));
        }
        var corner = p - grip * Cell;
        int x = (int)Math.Round((corner.X - Left) / Cell), y = (int)Math.Round((corner.Y - Top) / Cell);
        int id = x >= 0 && x < N && y >= 0 && y < N && Field.Contains(p) ? y * N + x : -1;
        return (new Point(Left + x * Cell, Top + y * Cell), new(selected, id));
    }

    public override void Down(Point p)
    {
        current = start = p;
        gravityDown = Gravity.Contains(p);
        pressedCell = HitCell(p);
        pressed = HitTray(p);
        if (Game.Slot(pressed) is Blocks.Piece piece)
        {
            var (origin, size) = TrayPosition(pressed, piece);
            grip = (p - origin) / size;
            if (grip.X < 0 || grip.Y < 0 || grip.X >= piece.Width || grip.Y >= piece.Height)
                grip = new Vector(piece.Width / 2d, piece.Height / 2d);
        }
        else if (!gravityDown && pressedCell < 0) selected = -1;
        Animate();
    }

    public override void Move(Point p)
    {
        if (pressed >= 0 && (p - start).LengthSquared > 25) { dragging = true; selected = pressed; }
        current = p;
        Animate();
    }

    public override void Up(Point p)
    {
        current = p;
        if (pressed >= 0 && (p - start).LengthSquared > 25) { dragging = true; selected = pressed; }
        Play? action = null;
        if (dragging) action = Target(p).Action;
        else if (gravityDown && Gravity.Contains(p)) action = new Play(-1);
        else if (pressed >= 0 && HitTray(p) == pressed) selected = selected == pressed ? -1 : pressed;
        else if (pressedCell >= 0 && HitCell(p) == pressedCell && selected >= 0) action = new Play(selected, pressedCell);
        pressed = pressedCell = -1;
        if (dragging && action is Play drop && !Game.CanPlay(drop)) selected = -1;
        dragging = gravityDown = false;
        if (action is Play play) Perform(play);
        Animate();
    }

    private void Perform(Play action)
    {
        if (!Game.CanPlay(action)) return;
        selected = -1;
        int[] before = [.. Game.Grid];
        bool[] gems = [.. Game.Gems];
        if (Game.Slot(action.From) is Blocks.Piece piece)
            for (int i = 0; i < piece.Cells.Count; i++)
            {
                int cell = action.To + piece.Cells[i];
                before[cell] = piece.Color;
                gems[cell] = piece.GemIndex == i;
            }
        if (!Commit(action) || !Animations || action.From != -1 && Game.LastClear == 0) return;
        fallTime = action.From == -1 ? 285 : 0;
        for (int col = 0; col < N; col++)
        {
            int bottom = N * (N - 1) + col;
            for (int i = bottom; i >= 0; i -= N)
            {
                if (before[i] == 0) continue;
                int dest = before[i] < 0 || fallTime == 0 ? i : bottom;
                moving.Add(new(i, dest, before[i], gems[i]));
                bottom = dest - N;
            }
        }
        watch.Restart();
        timer.Start();
    }

    private void DrawMotion(DrawingContext dc)
    {
        double ms = watch.Elapsed.TotalMilliseconds;
        foreach (var m in moving)
        {
            if (ms < fallTime)
            {
                double t = Math.Min(1, ms / (fallTime * .95));
                Paint(dc, At(m.From) + (At(m.To) - At(m.From)) * (t * t), Cell, m.Color, m.Gem);
            }
            else if (Game.Grid[m.To] != m.Color)
            {
                double fade = Math.Clamp((ms - fallTime) / 190, 0, 1);
                var p = At(m.To) + new Vector(Cell / 2, Cell / 2);
                double size = Cell * (1 - fade * fade);
                dc.PushOpacity(1 - fade);
                Paint(dc, p - new Vector(size / 2, size / 2), size, m.Color, m.Gem);
                dc.DrawEllipse(null, new Pen(m.Gem ? Brushes.White : Gold, 2.5), p, fade * 42, fade * 42);
                dc.Pop();
            }
        }
    }

    public override bool KeyDown(Key key)
    {
        if (Busy) return false;
        int slot = (int)key - (int)Key.D1;
        if (slot is < 0 or > 2) slot = (int)key - (int)Key.NumPad1;
        if (Game.Slot(slot) != null) selected = slot;
        else if (key == Key.Escape && selected >= 0) selected = -1;
        else if (key == Key.Space) Perform(new(-1));
        else if (key == Key.Enter && Hint is Play hint) Perform(hint);
        else return false;
        Animate();
        return true;
    }

    private void EndMotion()
    {
        timer.Stop();
        watch.Reset();
        moving.Clear();
    }

    public override void Cancel()
    {
        EndMotion();
        dragging = gravityDown = false;
        selected = pressed = pressedCell = -1;
        current = new Point(-900, -900);
    }
}
