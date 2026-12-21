using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SolitaireCollection.Core;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed class SudokuBoard : Board
{
    private const int Left = 200, Top = 20, Size = 80, Side = Size * 9;
    private static readonly Rect Grid = new(Left, Top, Side, Side);
    private static readonly Rect[] Keys = Enumerable.Range(0, 9)
        .Select(i => new Rect(986 + i % 3 * 143, 125 + i / 3 * 136, 128, 121))
        .Append(new Rect(986, 541, 200, 86)).Append(new Rect(1200, 541, 200, 86)).ToArray();
    private static readonly Brush Ink = ColorBrush(0x102B50), Blue = ColorBrush(0x0661CF),
        Error = ColorBrush(0xBC2844), Note = ColorBrush(0x395A84), Gold = ColorBrush(0xFFBD32),
        Working = ColorBrush(0xD5EDFF), Region = ColorBrush(0xE9F5FF), Matching = ColorBrush(0xABE3FF),
        Focus = ColorBrush(0x9DEFCF), Hover = ColorBrush(0xD0FFF0), Conflict = ColorBrush(0xFFE0E1),
        Frame = ColorBrush(0x05244D), Mint = ColorBrush(0x65FAB4), Dim = ColorBrush(0x406FAD);
    private static readonly Brush Button = Gradient(0x1258A3, 0x073570), Over = Gradient(0x237ECD, 0x12559F),
        Active = Gradient(0x94FFD5, 0x4FE3A6), Suggest = Gradient(0xFFF6C5, 0xFFD269);
    private static readonly Typeface Typeface = new(new FontFamily("Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    private readonly Dictionary<(string, double, Brush), FormattedText> glyphs = [];
    private Sudoku Puzzle => (Sudoku)Round;
    private int selected, hover = -1;
    private bool notes;

    public SudokuBoard(Session session, Words words) : base(session, words)
    {
        selected = Enumerable.Range(0, 81).FirstOrDefault(i => Puzzle.Entries[i] == 0);
    }

    public override string Status => $"{Words[Label.Remaining]}  {Puzzle.Entries.Count(digit => digit == 0)}";

    private static SolidColorBrush ColorBrush(uint rgb) =>
        new(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
    private static LinearGradientBrush Gradient(uint a, uint b) =>
        new(ColorBrush(a).Color, ColorBrush(b).Color, 90);

    private void Center(DrawingContext dc, string text, double x, double y, double size, Brush ink)
    {
        if (!glyphs.TryGetValue((text, size, ink), out var glyph))
            glyphs[(text, size, ink)] = glyph = new FormattedText(text, CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, Typeface, size, ink, 1);
        dc.DrawText(glyph, new Point(x - glyph.Width / 2, y - glyph.Height / 2 - size * 0.045));
    }

    public override void Draw(DrawingContext dc)
    {
        var puzzle = Puzzle;
        var shadow = Grid;
        shadow.Offset(0, 7);
        dc.DrawRoundedRectangle(Frame, new Pen(Frame, 6), shadow, 13, 13);
        dc.DrawRoundedRectangle(Brushes.White, null, Grid, 12, 12);
        dc.PushClip(new RectangleGeometry(Grid, 12, 12));
        int focus = puzzle.Entries[selected];
        for (int i = 0; i < 81; i++)
        {
            int row = i / 9, column = i % 9, digit = puzzle.Entries[i];
            double x = Left + column * Size, y = Top + row * Size;
            bool conflict = puzzle.HasConflict(i);
            Brush? fill = i == selected ? Focus : conflict ? Conflict : i == hover ? Hover :
                digit != 0 && digit == focus ? Matching :
                row == selected / 9 || column == selected % 9 ? Working :
                i / 27 == selected / 27 && column / 3 == selected % 9 / 3 ? Region : null;
            if (fill != null) dc.DrawRectangle(fill, null, new Rect(x, y, Size, Size));
            if (digit != 0)
                Center(dc, digit.ToString(), x + Size / 2, y + Size / 2, 50,
                    conflict ? Error : puzzle.Puzzle[i] == 0 ? Blue : Ink);
            else if (puzzle.Notes[i] != 0)
                for (int n = 0; n < 9; n++)
                    if ((puzzle.Notes[i] & (1 << n)) != 0)
                        Center(dc, (n + 1).ToString(), x + 16 + n % 3 * 24, y + 16 + n / 3 * 24, 21, Note);
        }

        var thin = new Pen(ColorBrush(0xA7BCD3), 1.35);
        var bold = new Pen(Ink, 4);
        for (int i = 1; i < 9; i++)
        {
            var pen = i % 3 == 0 ? bold : thin;
            dc.DrawLine(pen, new(Left + Size * i, Top), new(Left + Size * i, Top + Side));
            dc.DrawLine(pen, new(Left, Top + Size * i), new(Left + Side, Top + Size * i));
        }
        void Outline(int index, Brush ink) => dc.DrawRoundedRectangle(null, new Pen(ink, 4),
            new Rect(Left + Size * (index % 9) + 4, Top + Size * (index / 9) + 4, Size - 8, Size - 8), 3, 3);
        Outline(selected, ColorBrush(0x00977D));
        if (Hint is Play hint) Outline(hint.From, Gold);
        dc.Pop();
        dc.DrawRoundedRectangle(null, new Pen(Frame, 4), Grid, 12, 12);
        DrawKeys(dc, focus);
    }

    private void DrawKeys(DrawingContext dc, int focus)
    {
        for (int i = 0; i < Keys.Length; i++)
        {
            var rect = Keys[i];
            bool active = i == 9 ? notes : i + 1 == focus;
            bool suggested = Hint?.To == i + 1;
            bool over = hover == 81 + i;
            Brush ink = active || suggested ? Ink : Brushes.White;
            var underside = rect;
            underside.Offset(0, 5);
            dc.DrawRoundedRectangle(Frame, new Pen(Frame, 2), underside, 13, 13);
            dc.DrawRoundedRectangle(suggested ? Suggest : active ? Active : over ? Over : Button,
                new Pen(over || active ? Brushes.White : suggested ? Gold : ColorBrush(0x76BDEB), 2),
                rect, 13, 13);
            double x = rect.X + rect.Width / 2, y = rect.Y + rect.Height / 2;
            if (i < 9)
            {
                Center(dc, (i + 1).ToString(), x, y - 9, 58, ink);
                int count = Puzzle.Entries.Count(d => d == i + 1);
                for (int j = 0; j < 9; j++)
                    dc.DrawRoundedRectangle(j < count ? active || suggested ? Ink : Mint : active || suggested ?
                        Brushes.White : Dim, null, new Rect(x - 43 + j * 10, y + 36, 6, 6), 2, 2);
                continue;
            }
            dc.PushTransform(new TranslateTransform(rect.Left + 22, y - 16));
            var outline = new Pen(ink, 2.8) { LineJoin = PenLineJoin.Round };
            dc.DrawGeometry(null, outline, Geometry.Parse(i == 9
                ? "M2,30 L4,21 23,2 Q25,0 27,2 L31,6 Q33,8 31,10 L12,28 Z M4,21 L12,28 M19,6 L27,14"
                : "M1,20 L19,2 Q21,0 23,2 L32,11 14,29 10,29 Z M10,11 L21,22 M10,29 H33"));
            dc.Pop();
            Center(dc, Words[i == 9 ? Label.Notes : Label.Erase], x + 19, y, 27, ink);
        }
    }

    private static int Hit(Point p)
    {
        if (p.X >= Left && p.Y >= Top && p.X < Grid.Right && p.Y < Grid.Bottom)
            return (int)((p.Y - Top) / Size) * 9 + (int)((p.X - Left) / Size);
        for (int i = 0; i < Keys.Length; i++)
            if (Keys[i].Contains(p)) return 81 + i;
        return -1;
    }

    public override void Move(Point p)
    {
        int next = Hit(p);
        if (next == hover) return;
        hover = next;
        Refresh();
    }

    public override void Down(Point p)
    {
        int index = Hit(p);
        if (index < 0) return;
        if (index < 81) selected = index;
        else if (index == 90) notes = !notes;
        else Enter(index == 91 ? 0 : index - 80);
        Refresh();
    }

    private void Enter(int digit) => Commit(new Play(selected, digit, notes && digit != 0 ? 1 : -1));

    public override bool KeyDown(Key key)
    {
        int code = (int)key;
        if (code >= (int)Key.D0 && code <= (int)Key.D9) Enter(code - (int)Key.D0);
        else if (code >= (int)Key.NumPad0 && code <= (int)Key.NumPad9) Enter(code - (int)Key.NumPad0);
        else switch (key)
        {
            case Key.Left: if (selected % 9 > 0) selected--; break;
            case Key.Right: if (selected % 9 < 8) selected++; break;
            case Key.Up: if (selected >= 9) selected -= 9; break;
            case Key.Down: if (selected < 72) selected += 9; break;
            case Key.Delete or Key.Back: Enter(0); break;
            case Key.N or Key.Space: notes = !notes; break;
            case Key.Enter when Hint is Play hint: selected = hint.From; Commit(hint); break;
            default: return false;
        }
        Refresh();
        return true;
    }

    public override void Cancel() => hover = -1;
}
