using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SolitaireCollection.Core;

namespace SolitaireCollection.Desktop;

internal sealed class PeaksBoard : Board
{
    private const int Stock = Pyramid.Stock, Waste = Pyramid.Waste, Previous = Pyramid.PreviousWaste;
    private static readonly Brush Shade = new SolidColorBrush(Color.FromArgb(34, 9, 29, 66));
    private static readonly Brush Navy = new SolidColorBrush(Color.FromRgb(10, 40, 85));
    private static readonly Pen Edge = new(new SolidColorBrush(Color.FromRgb(148, 212, 255)), 1.6);
    private readonly Rect[] slots = new Rect[31];
    private int selected = -1, pressed = -1, hover = -1;
    private Point start, current;
    private bool dragging;

    public PeaksBoard(Session session, Words words) : base(session, words)
    {
        bool pyramid = Round is Pyramid;
        double height = pyramid ? 160 : 192;
        double width = height * CardArt.Aspect, pitch = width + 12;
        double step = pyramid ? 62 : 106;
        int rows = pyramid ? 7 : 4;
        double top = (760 - ((rows - 1) * step + height * 2 + 28)) / 2;
        Rect Slot(double col, double y) => new(800 + col * pitch - width / 2, y, width, height);
        int id = 0;
        for (int row = 0; row < rows; row++)
        {
            int count = pyramid ? row + 1 : row == 3 ? 10 : 3 * (row + 1);
            for (int i = 0; i < count; i++)
            {
                double col = pyramid || row == 3 ? i - (count - 1) * .5 :
                    (i / (row + 1) - 1) * 3 + i % (row + 1) - row * .5;
                slots[id++] = Slot(col, top + row * step);
            }
        }
        double bottom = top + (rows - 1) * step + height + 28;
        double gap = Round is Pyramid { TwoWaste: true } ? 1.08 : .58;
        slots[Stock] = Slot(-gap, bottom);
        slots[Waste] = Slot(gap, bottom);
        slots[Previous] = gap > 1 ? Slot(0, bottom) : Rect.Empty;
    }

    public override string Status => Round is Pyramid pyramid
        ? $"{Words[Label.Pass]} {pyramid.Pass} / {Pyramid.MaxPasses}"
        : $"{Words[Label.Streak]} {((TriPeaks)Round).Streak}";

    private bool Exposed(int id) => Round is Pyramid p ? p.IsExposed(id) : ((TriPeaks)Round).IsExposed(id);
    private bool CanDraw => Round is Pyramid p ? p.CanPlay(new(Stock)) : ((TriPeaks)Round).CanPlay(new(Stock));

    private Card? CardAt(int id) => Round switch
    {
        Pyramid p when id == Previous => p.PreviousWasteCard,
        Pyramid p when id == Waste => p.WasteCard,
        Pyramid p => p.Layout[id],
        TriPeaks t when id == Waste => t.WasteCard,
        TriPeaks t => t.Layout[id],
        _ => null
    };

    private int Hit(Point point)
    {
        for (int id = Previous; id >= 0; id--)
        {
            if (!slots[id].Contains(point)) continue;
            if (id == Stock) return CanDraw ? Stock : -1;
            if (CardAt(id) == null) continue;
            return id == Waste || Exposed(id) ? id : -1;
        }
        return -1;
    }

    private Play? Pair(int from, int to)
    {
        if (from < 0 || from == Stock || to < 0) return null;
        if (Round is Pyramid p) return p.CanPlay(new(from, to)) ? new Play(from, to) : null;
        return to == Waste ? ((TriPeaks)Round).Tap(from) : null;
    }

    private bool Lit(int id)
    {
        if (Hint is Play hint && (hint.From == id || hint.To == id ||
            Round is TriPeaks && hint.From < Stock && id == Waste)) return true;
        if (id == selected || id == pressed) return true;
        if (dragging) return id == hover && Pair(pressed, id).HasValue;
        if (selected >= 0 && Pair(selected, id).HasValue) return true;
        return id == hover && (Round is Pyramid || id == Stock || ((TriPeaks)Round).CanPlay(new(id)));
    }

    public override void Draw(DrawingContext dc)
    {
        for (int id = 0; id < Stock; id++)
        {
            if (CardAt(id) is not Card card || dragging && pressed == id) continue;
            bool covered = !Exposed(id);
            bool back = covered && Round is TriPeaks { FaceUp: false };
            CardArt.Draw(dc, slots[id], back ? null : card, Lit(id));
            if (covered && !back)
            {
                double r = slots[id].Width * .058;
                dc.DrawRoundedRectangle(Shade, null, slots[id], r, r);
            }
        }

        int count = Round is Pyramid pyramid ? pyramid.StockCount : ((TriPeaks)Round).StockCount;
        var deck = slots[Stock];
        if (count == 0) CardArt.Slot(dc, deck, CanDraw ? "↻" : "×", Lit(Stock));
        else
        {
            for (int i = Math.Min(3, (count - 1) / 5); i > 0; i--)
                CardArt.Draw(dc, Rect.Offset(deck, -i * 2, i * 1.2), null);
            CardArt.Draw(dc, deck, null, Lit(Stock));
            var center = new Point(deck.Left + deck.Width / 2, deck.Bottom - 11);
            dc.DrawRoundedRectangle(Navy, Edge, new Rect(center.X - 23, center.Y - 15, 46, 30), 15, 15);
            var text = new FormattedText(count.ToString(CultureInfo.CurrentCulture), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 19, Brushes.White, 1);
            dc.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2 - 1));
        }
        for (int id = Waste; id <= Previous; id++)
        {
            if (slots[id].IsEmpty) continue;
            if (CardAt(id) is Card card && !(dragging && pressed == id))
                CardArt.Draw(dc, slots[id], card, Lit(id));
            else CardArt.Slot(dc, slots[id]);
        }
        if (dragging)
            CardArt.Draw(dc, Rect.Offset(slots[pressed], current - start), CardAt(pressed), true);
    }

    public override void Down(Point p)
    {
        start = current = p;
        pressed = hover = Hit(p);
        if (pressed < 0) selected = -1;
        Refresh();
    }

    public override void Move(Point p)
    {
        current = p;
        int id = Hit(p);
        if (pressed >= 0 && pressed != Stock && Exposed(pressed) && (p - start).LengthSquared > 25)
            dragging = true;
        if (!dragging && hover == id) return;
        hover = id;
        Refresh();
    }

    public override void Up(Point p)
    {
        int from = pressed, to = Hit(p);
        bool dragged = dragging;
        pressed = -1;
        dragging = false;
        Play? action = null;
        if (dragged) action = Pair(from, to);
        else if (from >= 0 && from == to)
        {
            if (from == Stock) action = new Play(Stock);
            else if (Pair(selected, from) is Play pair) action = pair;
            else if (Round is Pyramid game)
            {
                if (SingleClick || game.CanPlay(new(from))) action = game.Tap(from);
                selected = selected == from ? -1 : from;
            }
            else
            {
                var move = ((TriPeaks)Round).Tap(from);
                if (SingleClick || selected == from) action = move;
                selected = move.HasValue ? from : -1;
            }
        }
        if (action is Play play)
        {
            selected = hover = -1;
            Commit(play);
        }
        else Refresh();
    }

    public override bool KeyDown(Key key)
    {
        if (key != Key.Space || !CanDraw) return false;
        Cancel();
        return Commit(new Play(Stock));
    }

    public override void Cancel()
    {
        selected = pressed = hover = -1;
        dragging = false;
    }
}
