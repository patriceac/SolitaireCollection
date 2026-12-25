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
        .Select(i => new Rect(986 + i % 3 * 143, 292 + i / 3 * 136, 128, 121))
        .Append(new Rect(986, 185, 200, 86)).Append(new Rect(1200, 185, 200, 86)).ToArray();
    private static readonly Brush Ink = ColorBrush(0x172535), Blue = ColorBrush(0x004BB0),
        Error = ColorBrush(0xAD1436), Note = ColorBrush(0x374D68), Gold = ColorBrush(0xF5A800),
        Working = ColorBrush(0xDBEDFF), Region = ColorBrush(0xEEF5FD), Matching = ColorBrush(0xB6D9FF),
        Focus = ColorBrush(0x92C6FF), Hover = ColorBrush(0xCADFFF), Conflict = ColorBrush(0xFFE0E1),
        Frame = ColorBrush(0x858C93), Shadow = ColorBrush(0xABBBCA);
    private static readonly Brush Button = Gradient(0xE2F3FF, 0xB7DDF9), Over = Gradient(0xD4EEFF, 0xA7D3F9),
        Active = Gradient(0xB0D9FF, 0x84BEFA), Suggest = Gradient(0xFFF6C5, 0xFFD269);
    private static readonly Typeface Digit = new("Segoe UI");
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

    private void Center(DrawingContext dc, string text, double x, double y, double size, Brush ink, bool cell = false)
    {
        if (!glyphs.TryGetValue((text, size, ink), out var glyph))
            glyphs[(text, size, ink)] = glyph = new FormattedText(text, CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, cell ? Digit : Typeface, size, ink, 1);
        dc.DrawText(glyph, new Point(x - glyph.Width / 2, y - glyph.Height / 2 - size * 0.045));
    }

    public override void Draw(DrawingContext dc)
    {
        var puzzle = Puzzle;
        var shadow = Grid;
        shadow.Offset(0, 5);
        dc.DrawRectangle(Shadow, null, shadow);
        dc.DrawRectangle(Brushes.White, null, Grid);
        int focus = hover is >= 81 and <= 89 ? hover - 80 : puzzle.Entries[selected];
        for (int i = 0; i < 81; i++)
        {
            int row = i / 9, column = i % 9, digit = puzzle.Entries[i];
            double x = Left + column * Size, y = Top + row * Size;
            bool conflict = puzzle.HasConflict(i);
            Brush? fill = i == selected ? Focus : conflict ? Conflict : i == hover ? Hover :
                digit != 0 && digit == focus ? Matching :
                row == selected / 9 || column == selected % 9 ? Working :
                puzzle.Region(i) == puzzle.Region(selected) ? Region : null;
            if (fill != null) dc.DrawRectangle(fill, null, new Rect(x, y, Size, Size));
            if (digit != 0)
                Center(dc, digit.ToString(), x + Size / 2, y + Size / 2, 50,
                    conflict ? Error : puzzle.Puzzle[i] == 0 ? Blue : Ink, cell: true);
            else if (puzzle.Notes[i] != 0)
            {
                int legal = puzzle.Candidates(i);
                for (int n = 0; n < 9; n++)
                    if ((puzzle.Notes[i] & (1 << n)) != 0)
                    {
                        var center = new Point(x + 16 + n % 3 * 24, y + 16 + n / 3 * 24);
                        bool valid = (legal & (1 << n)) != 0, matched = focus == n + 1;
                        if (matched) dc.DrawEllipse(valid ? Blue : Error, null, center, 12, 12);
                        Center(dc, (n + 1).ToString(), center.X, center.Y, 21, matched ? Brushes.White : valid ? Note : Error);
                    }
            }
        }

        var thin = new Pen(ColorBrush(0xBEC5CA), 1.2);
        var bold = new Pen(Frame, 3.5) { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square };
        for (int i = 1; i < 9; i++)
        {
            dc.DrawLine(thin, new(Left + Size * i, Top), new(Left + Size * i, Top + Side));
            dc.DrawLine(thin, new(Left, Top + Size * i), new(Left + Side, Top + Size * i));
        }
        for (int i = 0; i < 81; i++)
        {
            double x = Left + i % 9 * Size, y = Top + i / 9 * Size;
            if (i % 9 != 0 && puzzle.Region(i) != puzzle.Region(i - 1))
                dc.DrawLine(bold, new(x, y), new(x, y + Size));
            if (i >= 9 && puzzle.Region(i) != puzzle.Region(i - 9))
                dc.DrawLine(bold, new(x, y), new(x + Size, y));
        }
        void Outline(int index, Brush ink) => dc.DrawRoundedRectangle(null, new Pen(ink, 4),
            new Rect(Left + Size * (index % 9) + 4, Top + Size * (index / 9) + 4, Size - 8, Size - 8), 3, 3);
        Outline(selected, Blue);
        if (Hint is Play hint) Outline(hint.From, Gold);
        dc.DrawRectangle(null, bold, Grid);
        DrawKeys(dc, focus);
    }

    private void DrawKeys(DrawingContext dc, int focus)
    {
        bool irregular = Session.Option == Sudoku.Irregular;
        var mode = irregular ? Words.Option(GameKind.Sudoku, Sudoku.Irregular) :
            new Translation("Classic", "Classique", "Clásico").In(Words.Active);
        dc.DrawRoundedRectangle(Brushes.White, new Pen(Shadow, 2), new Rect(986, 65, 414, 100), 9, 9);
        Center(dc, mode, 1193, 92, 24, Note);
        Center(dc, Words.Option(GameKind.Sudoku, irregular ? 1 : Session.Option), 1193, 133, 34, Blue);
        for (int i = 0; i < Keys.Length; i++)
        {
            var rect = Keys[i];
            bool active = i == 9 ? notes : i + 1 == focus;
            bool suggested = Hint?.To == i + 1;
            bool over = hover == 81 + i;
            var underside = rect;
            underside.Offset(0, 4);
            dc.DrawRoundedRectangle(Shadow, null, underside, 9, 9);
            dc.DrawRoundedRectangle(suggested ? Suggest : active ? Active : over ? Over : Button,
                new Pen(over || active ? Blue : suggested ? Gold : Shadow, 2), rect, 9, 9);
            double x = rect.X + rect.Width / 2, y = rect.Y + rect.Height / 2;
            if (i < 9)
            {
                bool marked = notes && (Puzzle.Notes[selected] & 1 << i) != 0;
                int left = Math.Max(0, 9 - Puzzle.Entries.Count(d => d == i + 1));
                Center(dc, (i + 1).ToString(), x, y, 58, marked ? Blue : left == 0 ? Shadow : Ink);
                if (marked) dc.DrawEllipse(Blue, null, new Point(rect.Left + 17, rect.Top + 17), 6, 6);
                Center(dc, left.ToString(), rect.Right - 18, rect.Top + 18, 21, Note);
                continue;
            }
            dc.PushTransform(new TranslateTransform(rect.Left + 22, y - 16));
            var outline = new Pen(Ink, 2.8) { LineJoin = PenLineJoin.Round };
            dc.DrawGeometry(null, outline, Geometry.Parse(i == 9
                ? "M2,30 L4,21 23,2 Q25,0 27,2 L31,6 Q33,8 31,10 L12,28 Z M4,21 L12,28 M19,6 L27,14"
                : "M1,20 L19,2 Q21,0 23,2 L32,11 14,29 10,29 Z M10,11 L21,22 M10,29 H33"));
            dc.Pop();
            Center(dc, Words[i == 9 ? Label.Notes : Label.Erase], x + 19, y, 27, Ink);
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

    public override void RightClick(Point p)
    {
        int key = Hit(p);
        if (key is >= 81 and <= 89) Enter(key - 80, true);
    }

    private void Enter(int digit, bool temporaryNote = false) =>
        Commit(new Play(selected, digit, (notes || temporaryNote) && digit != 0 ? 1 : -1));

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
