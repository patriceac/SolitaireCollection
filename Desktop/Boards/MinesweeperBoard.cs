using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SolitaireCollection.Core;
using static SolitaireCollection.Desktop.UI;

namespace SolitaireCollection.Desktop;

internal sealed class MinesweeperBoard : Board
{
    private static readonly Brush Covered = Gradient("#4888D7", "#194E90"),
        Over = Gradient("#76BFFF", "#2C70BD"), Revealed = Gradient("#E2F5FF", "#BCE4FF"),
        Panel = Gradient("#183568", "#0A193C"), Track = Gradient("#5DF5B1", "#22CF97"),
        Steel = Gradient("#FFFFFF", "#B4CADF"), Flag = Gradient("#FF5454", "#DC0015"),
        Explosion = Gradient("#FFAC77", "#FC3D42"), Dark = Ink("#06153B");
    private static readonly Pen GridLine = new(Ink("#8FB7DC"), 1), Edge = new(Ink("#619BD6"), 2),
        Gleam = new(Ink("#64FFFFFF"), 1.6), Focus = new(Mint, 3), Suggest = new(Ink("#FFEC77"), 4);
    private static readonly Brush[] Numbers = [Brushes.Transparent, Ink("#0638DC"), Ink("#008D40"),
        Ink("#E0181B"), Ink("#7428C4"), Ink("#A41443"), Ink("#067F91"), Ink("#172444"), Ink("#556073")];
    private static readonly Typeface Typeface = new(new FontFamily("Segoe UI"), FontStyles.Normal,
        FontWeights.Bold, FontStretches.Normal);
    private static readonly Geometry Pennant = Geometry.Parse("M-9,-17 Q3,-16 16,-7 Q4,-5 -9,1 Z");
    private readonly Rect field, counter, toggle;
    private readonly double dx, dy;
    private readonly FormattedText[] digits;
    private int hover = -1, cursor;
    private bool keyboard, flagMode;
    private Minesweeper Game => (Minesweeper)Round;
    public override string Status => Words[Label.InProgress];

    public MinesweeperBoard(Session session, Words words) : base(session, words)
    {
        bool wide = Game.Width == 30;
        field = wide ? new(28, 76, 1140, 608) : new(247, 30, 760, 704);
        dx = field.Width / Game.Width;
        dy = field.Height / Game.Height;
        counter = new(wide ? 1200 : 1092, 116, 372, 206);
        toggle = new(counter.X, 348, counter.Width, 114);
        cursor = Game.Height / 2 * Game.Width + Game.Width / 2;
        digits = Numbers.Select((color, i) => Caption(i.ToString(), dy * .83, color)).ToArray();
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
        dc.DrawRoundedRectangle(Dark, new Pen(Ink("#40000A27"), 8), shadow, 22, 22);
        dc.DrawRoundedRectangle(Dark, new Pen(Gradient("#9C9BE1", "#605EAD"), 6), rim, 21, 21);
        dc.PushClip(new RectangleGeometry(field, 14, 14));
        var game = Game;
        for (int i = 0; i < game.Width * game.Height; i++)
        {
            double x = field.X + i % game.Width * dx, y = field.Y + i / game.Width * dy;
            double cx = x + dx / 2, cy = y + dy / 2;
            var cell = new Rect(x, y, dx, dy);
            if (game.IsOpen(i))
            {
                dc.DrawRectangle(Revealed, GridLine, cell);
                int count = game.Adjacent(i);
                if (count > 0) Center(dc, digits[count], cx, cy);
            }
            else
            {
                cell.Inflate(-1.1, -1.1);
                bool flagged = game.IsFlagged(i) || game.IsWon;
                var fill = game.Exploded == i ? Explosion : flagged || hover == i ? Over : Covered;
                dc.DrawRoundedRectangle(fill, null, cell, 5, 5);
                dc.DrawLine(Gleam, new(x + 5, y + 2.4), new(x + dx - 5, y + 2.4));
                if (flagged)
                {
                    DrawFlag(dc, cx, cy, dy / 47);
                    if (game.IsLost && !game.IsMine(i))
                    {
                        var cross = new Pen(Brushes.White, 4);
                        cell.Inflate(-6, -6);
                        dc.DrawLine(cross, cell.TopLeft, cell.BottomRight);
                        dc.DrawLine(cross, cell.BottomLeft, cell.TopRight);
                    }
                }
                else if (game.IsLost && game.IsMine(i)) DrawMine(dc, cx, cy, dy * .38);
            }
            if (i == Hint?.From || keyboard && cursor == i)
                dc.DrawRoundedRectangle(null, i == Hint?.From ? Suggest : Focus, Rect.Inflate(cell, -2, -2), 5, 5);
        }
        dc.Pop();
        dc.DrawRoundedRectangle(Panel, Edge, counter, 18, 18);
        dc.DrawRoundedRectangle(Panel, hover == -2 ? Focus : Edge, toggle, 18, 18);
        Center(dc, Caption(Words[Label.MinesRemaining], 33, Brushes.White), counter.X + 186, counter.Y + 46);
        DrawMine(dc, counter.X + 107, counter.Y + 135, 38);
        int left = game.IsWon ? 0 : game.MineCount - game.Flags;
        Center(dc, Caption(left.ToString(), 61, Mint), counter.X + 262, counter.Y + 136);
        Center(dc, Caption(Words[Label.FlagMode], 29, Brushes.White), toggle.X + 133, toggle.Y + 56);
        var track = new Rect(toggle.Right - 124, toggle.Y + 32, 94, 50);
        dc.DrawRoundedRectangle(flagMode ? Track : Field, new Pen(flagMode ? Mint : Line, 2), track, 25, 25);
        dc.DrawEllipse(Brushes.White, null, new Point(track.X + (flagMode ? 69 : 25), track.Y + 25), 20, 20);
    }

    private static void DrawFlag(DrawingContext dc, double x, double y, double scale)
    {
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, x, y));
        dc.DrawLine(new Pen(Dark, 3), new(-10, -18), new(-10, 17));
        dc.DrawLine(new Pen(Steel, 1.6), new(-11, -18), new(-11, 17));
        dc.DrawGeometry(Flag, new Pen(Ink("#FFB286"), .9), Pennant);
        dc.Pop();
    }

    private static void DrawMine(DrawingContext dc, double x, double y, double radius)
    {
        var pin = new Pen(Steel, radius * .15);
        for (int i = 0; i < 4; i++)
        {
            var shaft = new Vector(Math.Cos(i * Math.PI / 4) * radius, Math.Sin(i * Math.PI / 4) * radius);
            dc.DrawLine(pin, new Point(x, y) - shaft, new Point(x, y) + shaft);
        }
        dc.DrawEllipse(Steel, null, new(x, y), radius * .74, radius * .74);
        dc.DrawEllipse(Navy, null, new(x, y), radius * .16, radius * .16);
    }

    private int Hit(Point p)
    {
        if (toggle.Contains(p)) return -2;
        if (!field.Contains(p) || p.X >= field.Right || p.Y >= field.Bottom) return -1;
        return (int)((p.Y - field.Y) / dy) * Game.Width + (int)((p.X - field.X) / dx);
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
        Commit(new Play(cell, flag ? Minesweeper.Flag : -1));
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
