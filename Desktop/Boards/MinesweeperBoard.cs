using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SolitaireCollection.Core;
using static SolitaireCollection.Desktop.UI;

namespace SolitaireCollection.Desktop;

internal sealed class MinesweeperBoard : Board
{
    private static readonly Brush Covered = Gradient("#8FD8FF", "#07589E"),
        Glow = new RadialGradientBrush(ColorOf("#A1EEFF"), ColorOf("#319CE9")) { RadiusX = .56, RadiusY = .56 },
        Over = Gradient("#ECFFFF", "#68E7FF"), Revealed = Gradient("#E4E6EA", "#FFFFFF"),
        Panel = Gradient("#383B4D", "#2C2E3D"), Track = Gradient("#5DF5B1", "#22CF97"),
        Steel = Gradient("#FFFFFF", "#B4CADF"), Flag = Gradient("#FF5454", "#DC0015"),
        Explosion = Gradient("#FFAC77", "#FC3D42"), Dark = Ink("#101119"), Recess = Gradient("#9197A1", "#F8F9FB");
    private static readonly Pen Edge = new(Ink("#585C70"), 2), Gleam = new(Ink("#B0FFFFFF"), 1.4),
        Focus = new(Ink("#154C95"), 3), Suggest = new(Ink("#FFDC35"), 4), Outline = new(Dark, 6);
    private static readonly Brush[] Numbers = [Brushes.Transparent, Ink("#008FAF"), Ink("#64850C"),
        Ink("#CF164E"), Ink("#6337A5"), Ink("#94162D"), Ink("#065565"), Ink("#172444"), Ink("#556073")];
    private static readonly Typeface Typeface = new(new FontFamily("Segoe UI"), FontStyles.Normal,
        FontWeights.Bold, FontStretches.Normal);
    private static readonly Geometry Pennant = Geometry.Parse("M-9,-17 Q3,-16 16,-7 Q4,-5 -9,1 Z");
    private readonly Rect field, counter, toggle;
    private readonly double step;
    private readonly FormattedText[] digits;
    private int hover = -1, cursor;
    private bool keyboard, flagMode;
    private Minesweeper Game => (Minesweeper)Round;
    public override string Status => Words[Game.IsWon ? Label.Victory : Game.IsLost ? Label.MineHit : Label.InProgress];

    public MinesweeperBoard(Session session, Words words) : base(session, words)
    {
        bool wide = Game.Width == 30;
        field = wide ? new(28, 76, 1140, 608) : new(204, 20, 720, 720);
        step = field.Width / Game.Width;
        counter = new(wide ? 1200 : 1024, 288, 372, 202);
        toggle = new(counter.X, 514, counter.Width, 114);
        cursor = Game.Height / 2 * Game.Width + Game.Width / 2;
        digits = Numbers.Select((color, i) => Caption(i.ToString(), step * .8, color)).ToArray();
    }

    private static LinearGradientBrush Gradient(string top, string bottom) => new(ColorOf(top), ColorOf(bottom), 90);
    private static FormattedText Caption(string text, double size, Brush ink) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface, size, ink, 1);
    private static void Center(DrawingContext dc, FormattedText text, double x, double y) =>
        dc.DrawText(text, new(x - text.Width / 2, y - text.Height * .53));

    public override void Draw(DrawingContext dc)
    {
        var rim = Rect.Inflate(field, 7, 7);
        var shadow = rim;
        shadow.Offset(0, 6);
        dc.DrawRoundedRectangle(Dark, new Pen(Ink("#3805070B"), 6), shadow, 13, 13);
        dc.DrawRoundedRectangle(Dark, Edge, rim, 13, 13);
        double radius = step * .1;
        dc.PushClip(new RectangleGeometry(field, radius, radius));
        var game = Game;
        int source = keyboard ? cursor : flagMode ? -1 : hover;
        int[] preview = game.ChordTargets(source);
        for (int i = 0; i < game.Width * game.Height; i++)
        {
            double x = field.X + i % game.Width * step, y = field.Y + i / game.Width * step;
            double cx = x + step / 2, cy = y + step / 2;
            var cell = new Rect(x + 1, y + 1, step - 2, step - 2);
            if (game.IsOpen(i))
            {
                dc.DrawRoundedRectangle(Recess, null, cell, 2, 2);
                var inside = Rect.Inflate(cell, -step * .023, -step * .026);
                inside.Offset(0, step * .017);
                dc.DrawRoundedRectangle(Revealed, null, inside, 2, 2);
                int count = game.Adjacent(i);
                if (count > 0) Center(dc, digits[count], cx, cy);
            }
            else
            {
                bool flagged = game.IsFlagged(i) || game.IsWon;
                bool exploded = game.Exploded == i;
                dc.DrawRoundedRectangle(exploded ? Explosion : Covered, null, cell, radius, radius);
                var face = Rect.Inflate(cell, -step * .015, -step * .049);
                face.Offset(0, -step * .036);
                dc.DrawRoundedRectangle(exploded ? Explosion : hover == i || preview.Contains(i) ? Over : Glow,
                    null, face, radius, radius);
                if (flagged)
                {
                    DrawFlag(dc, cx, cy, step / 47);
                    if (game.IsLost && !game.IsMine(i))
                    {
                        var cross = new Pen(Dark, 4);
                        cell.Inflate(-6, -6);
                        dc.DrawLine(cross, cell.TopLeft, cell.BottomRight);
                        dc.DrawLine(cross, cell.BottomLeft, cell.TopRight);
                    }
                }
                else if (game.IsLost && game.IsMine(i)) DrawMine(dc, cx, cy, step * .38, true);
            }
            if (i == Hint?.From || keyboard && cursor == i || preview.Length > 0 && (i == source || preview.Contains(i)))
            {
                var inset = Rect.Inflate(cell, -3, -3);
                if (i == Hint?.From) dc.DrawRoundedRectangle(null, Outline, inset, 4, 4);
                dc.DrawRoundedRectangle(null, i == Hint?.From ? Suggest : Focus, inset, 4, 4);
            }
        }
        dc.Pop();
        DrawFace(dc, new Point(counter.X + counter.Width / 2, 168), game.IsWon, game.IsLost);
        dc.DrawRoundedRectangle(Panel, hover == -2 ? Gleam : Edge, toggle, 18, 18);
        double iconX = counter.X + 65, valueX = counter.X + 226;
        DrawMine(dc, iconX, counter.Y + 48, 34);
        int left = game.IsWon ? 0 : game.MineCount - game.Flags;
        Center(dc, Caption(left.ToString(), 56, Brushes.White), valueX, counter.Y + 48);
        long seconds = Session.DisplaySeconds;
        string time = seconds < 3600 ? $"{seconds / 60:00}:{seconds % 60:00}" :
            $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}";
        DrawWatch(dc, iconX, counter.Y + 152, seconds);
        Center(dc, Caption(time, time.Length > 5 ? 39 : 52, Brushes.White), valueX, counter.Y + 150);
        Center(dc, Caption(Words[Label.FlagMode], 29, Brushes.White), toggle.X + 133, toggle.Y + 56);
        var track = new Rect(toggle.Right - 124, toggle.Y + 32, 94, 50);
        dc.DrawRoundedRectangle(flagMode ? Track : Field, new Pen(flagMode ? Mint : Line, 2), track, 25, 25);
        dc.DrawEllipse(Brushes.White, null, new Point(track.X + (flagMode ? 69 : 25), track.Y + 25), 20, 20);
    }

    private static void DrawWatch(DrawingContext dc, double x, double y, long seconds)
    {
        var rim = new Pen(Brushes.White, 5);
        dc.DrawEllipse(null, rim, new(x, y), 26, 26);
        dc.DrawLine(rim, new(x, y - 33), new(x, y - 26));
        dc.DrawLine(rim, new(x - 9, y - 34), new(x + 9, y - 34));
        dc.DrawLine(rim, new(x + 19, y - 19), new(x + 25, y - 25));
        double angle = seconds % 60 * Math.PI / 30;
        dc.DrawLine(new Pen(Brushes.White, 3.5), new(x, y), new(x + 19 * Math.Sin(angle), y - 19 * Math.Cos(angle)));
        dc.DrawEllipse(Brushes.White, null, new(x, y), 4, 4);
    }

    private static void DrawFace(DrawingContext dc, Point center, bool won, bool lost)
    {
        dc.PushTransform(new TranslateTransform(center.X, center.Y));
        dc.DrawEllipse(Dark, null, new Point(0, 6), 82, 82);
        var face = new RadialGradientBrush(ColorOf("#FFF980"), ColorOf("#FFAB12"))
            { GradientOrigin = new Point(.34, .23), RadiusX = .65, RadiusY = .65 };
        dc.DrawEllipse(face, new Pen(Ink("#FFE265"), 4), new(), 79, 79);
        var stroke = new Pen(Dark, 8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        foreach (int x in new[] { -27, 27 })
        {
            if (lost)
            {
                dc.DrawLine(stroke, new(x - 9, -28), new(x + 9, -8));
                dc.DrawLine(stroke, new(x - 9, -8), new(x + 9, -28));
            }
            else if (won)
            {
                dc.DrawRoundedRectangle(Dark, null, new Rect(x - 23, -35, 46, 36), 11, 11);
                dc.DrawLine(Gleam, new(x - 13, -12), new(x, -28));
            }
            else
            {
                dc.DrawEllipse(Dark, null, new Point(x, -21), 11, 17);
                dc.DrawEllipse(Brushes.White, null, new Point(x - 3, -28), 4, 5);
            }
        }
        if (won) dc.DrawLine(stroke, new(-58, -30), new(58, -30));
        if (lost) dc.DrawGeometry(null, stroke, Geometry.Parse("M-32,40 Q0,6 32,40"));
        else
        {
            dc.DrawGeometry(Dark, null, Geometry.Parse("M-44,10 Q0,21 44,10 C38,75 -38,75 -44,10Z"));
            dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M-38,15 Q0,24 38,15 L34,23 Q0,33 -34,23Z"));
            dc.DrawGeometry(Flag, null, Geometry.Parse("M-23,49 Q0,30 23,49 Q0,66 -23,49Z"));
        }
        dc.Pop();
    }

    private static void DrawFlag(DrawingContext dc, double x, double y, double scale)
    {
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, x, y));
        dc.DrawLine(new Pen(Dark, 3), new(-10, -18), new(-10, 17));
        dc.DrawLine(new Pen(Steel, 1.6), new(-11, -18), new(-11, 17));
        dc.DrawGeometry(Flag, new Pen(Ink("#FFB286"), .9), Pennant);
        dc.Pop();
    }

    private static void DrawMine(DrawingContext dc, double x, double y, double radius, bool onBoard = false)
    {
        var metal = onBoard ? Dark : Brushes.White;
        var pin = new Pen(metal, radius * .15);
        for (int i = 0; i < 4; i++)
        {
            var shaft = new Vector(Math.Cos(i * Math.PI / 4) * radius, Math.Sin(i * Math.PI / 4) * radius);
            dc.DrawLine(pin, new Point(x, y) - shaft, new Point(x, y) + shaft);
        }
        dc.DrawEllipse(metal, null, new(x, y), radius * .74, radius * .74);
        dc.DrawEllipse(onBoard ? Steel : Navy, null, new(x - radius * .2, y - radius * .23), radius * .16, radius * .16);
    }

    private int Hit(Point p)
    {
        if (toggle.Contains(p)) return -2;
        if (!field.Contains(p) || p.X >= field.Right || p.Y >= field.Bottom) return -1;
        return (int)((p.Y - field.Y) / step) * Game.Width + (int)((p.X - field.X) / step);
    }

    public override void Move(Point p)
    {
        int next = Hit(p);
        if (next == hover && !keyboard) return;
        keyboard = false;
        hover = next;
        Animate();
    }

    public override void Down(Point p)
    {
        if (toggle.Contains(p)) { flagMode = !flagMode; Animate(); return; }
        SelectCell(p, flagMode);
    }

    public override void RightClick(Point p) => SelectCell(p, true);

    private void SelectCell(Point p, bool flag)
    {
        int cell = Hit(p);
        if (cell < 0) return;
        keyboard = false;
        cursor = cell;
        if (!Commit(new Play(cell, flag ? Minesweeper.Flag : -1))) Animate();
    }

    public override bool KeyDown(Key key)
    {
        int w = Game.Width;
        switch (key)
        {
            case Key.Left: if (cursor % w > 0) cursor--; break;
            case Key.Right: if (cursor % w < w - 1) cursor++; break;
            case Key.Up: if (cursor >= w) cursor -= w; break;
            case Key.Down: if (cursor < w * (Game.Height - 1)) cursor += w; break;
            case Key.Escape when flagMode: flagMode = false; break;
            case Key.Space when flagMode:
            case Key.F: Commit(new Play(cursor, Minesweeper.Flag)); break;
            case Key.Enter when Hint is Play hint: cursor = hint.From; Commit(hint); break;
            case Key.Enter or Key.Space: Commit(new Play(cursor)); break;
            default: return false;
        }
        keyboard = true;
        Animate();
        return true;
    }
}
