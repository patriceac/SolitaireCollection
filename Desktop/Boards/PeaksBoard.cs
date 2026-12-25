using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolitaireCollection.Core;

namespace SolitaireCollection.Desktop;

internal sealed class PeaksBoard : Board
{
    private const int Stock = Pyramid.Stock, Waste = Pyramid.Waste, Previous = Pyramid.PreviousWaste,
        StockFace = Pyramid.StockFace;
    private const double FanStep = 2.7;
    private static readonly Brush Shade = new SolidColorBrush(Color.FromArgb(34, 9, 29, 66));
    private static readonly Brush Panel = UI.Ink("#69001714");
    private static readonly Geometry Advance = Geometry.Parse("M0,11 H23 V0 L42,17 L23,34 V23 H0Z");
    private static readonly DrawingGroup Guide = RankGuide();
    private readonly Rect[] slots = new Rect[StockFace + 1];
    private readonly Rect tray;
    private sealed record Flight(Rect Start, Rect End, Card Face, Card? Under, bool Flip, bool Remove);
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private Flight? flight;
    private int turning;
    private long started;
    private const int Duration = 165;
    private int selected = -1, pressed = -1, hover = -1;
    private Point start, current;
    private bool dragging;

    public PeaksBoard(Session session, Words words) : base(session, words)
    {
        bool pyramid = Round is Pyramid;
        double height = pyramid ? 166 : 162;
        double width = height * CardArt.Aspect, pitch = pyramid ? 178 : 152;
        double step = pyramid ? 48 : 98, gap = pyramid ? 58 : 84;
        int rows = pyramid ? 7 : 4;
        double top = (760 - ((rows - 1) * step + height * 2 + gap)) / 2;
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
        double bottom = top + (rows - 1) * step + height + gap;
        bool two = Round is Pyramid { TwoWaste: true };
        double fan = pyramid ? 0 : 22 * FanStep, spacing = pyramid ? 80 : 44;
        double span = fan + 2 * width + spacing + (two ? width + 18 : 0);
        tray = new Rect(800 - span / 2 - 14, bottom - 14, span + 28, height + 28);
        var deck = new Rect(tray.Left + 14 + fan, bottom, width, height);
        slots[Stock] = pyramid ? new Rect(deck.Right, bottom, spacing, height) : deck;
        slots[StockFace] = pyramid ? deck : Rect.Empty;
        slots[Waste] = Rect.Offset(deck, width + spacing, 0);
        slots[Previous] = two ? Rect.Offset(slots[Waste], width + 18, 0) : Rect.Empty;
        timer.Tick += (_, _) =>
        {
            if (Environment.TickCount64 - started >= Duration) EndFlight();
            Animate();
        };
    }

    public override bool Busy => flight != null && (Round.IsWon || Round.IsLost);

    public override string Status => Round is Pyramid pyramid
        ? $"{Words[Label.Pass]} {pyramid.Pass} / {Pyramid.MaxPasses}  ·  {Words[Label.Cards]} {pyramid.StockCount}"
        : $"{Words[Label.Streak]} {((TriPeaks)Round).Streak}  ·  {Words[Label.Cards]} {((TriPeaks)Round).StockCount}";

    private static DrawingGroup RankGuide()
    {
        var guide = new DrawingGroup();
        using (var dc = guide.Open())
        {
            dc.DrawRoundedRectangle(Panel, null, new Rect(1370, 25, 144, 248), 14, 14);
            void Ranks(string ranks, int x, int y, Brush color) => dc.DrawText(
                new FormattedText(ranks, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI Semibold"), 24, color, 1)
                    { TextAlignment = TextAlignment.Center, LineHeight = 32 }, new Point(x, y));
            Ranks("K", 1442, 35, Brushes.White);
            Ranks("Q\nJ\n10\n9\n8\n7", 1407, 67, Brushes.White);
            var line = new Pen(Brushes.White, 2);
            for (int i = 0; i < 6; i++)
                dc.DrawLine(line, new Point(1431, 84 + 32 * i), new Point(1453, 84 + 32 * i));
            Ranks("A\n2\n3\n4\n5\n6", 1477, 67, Brushes.White);
        }
        guide.Freeze();
        return guide;
    }

    private bool Exposed(int id) => Round is Pyramid p ? p.IsExposed(id) : ((TriPeaks)Round).IsExposed(id);
    private bool CanDraw => Round is Pyramid p ? p.CanPlay(new(Stock)) : ((TriPeaks)Round).CanPlay(new(Stock));

    private Card? CardAt(int id) => Round switch
    {
        Pyramid p when id == StockFace => p.StockCard,
        Pyramid p when id == Previous => p.PreviousWasteCard,
        Pyramid p when id == Waste => p.WasteCard,
        Pyramid p => p.Layout[id],
        TriPeaks t when id == Waste => t.WasteCard,
        TriPeaks t => t.Layout[id],
        _ => null
    };

    private int Hit(Point point)
    {
        for (int id = StockFace; id >= 0; id--)
        {
            var area = slots[id];
            if (id == Stock && Round is TriPeaks t)
                area.Union(Rect.Offset(area, -Math.Max(0, t.StockCount - 1) * FanStep, 0));
            if (!area.Contains(point)) continue;
            if (id == Stock || id == StockFace && CardAt(id) == null) return CanDraw ? Stock : -1;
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

    // A card grabbed by the corner can be over a valid partner even when the pointer is outside it.
    private int DropTarget(Point p)
    {
        int target = Hit(p);
        if (Pair(pressed, target).HasValue) return target;
        var card = Rect.Offset(slots[pressed], p - start);
        double best = card.Width * card.Height * .2;
        for (int id = 0; id <= StockFace; id++)
        {
            var overlap = Rect.Intersect(card, slots[id]);
            if (overlap.IsEmpty || overlap.Width * overlap.Height <= best || !Pair(pressed, id).HasValue) continue;
            best = overlap.Width * overlap.Height;
            target = id;
        }
        return target;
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
        double t = Math.Min(1, (Environment.TickCount64 - started) / (double)Duration);
        for (int id = 0; id < Stock; id++)
        {
            if (CardAt(id) is not Card card || dragging && pressed == id) continue;
            bool covered = !Exposed(id);
            bool back = covered && Round is TriPeaks { FaceUp: false };
            var box = slots[id];
            if ((turning & (1 << id)) != 0)
            {
                box.Inflate(-box.Width * .48 * (1 - Math.Abs(Math.Cos(t * Math.PI))), 0);
                back = t < .5;
            }
            CardArt.Draw(dc, box, back ? null : card, Lit(id));
            if (covered && Round is TriPeaks { FaceUp: true })
            {
                double r = slots[id].Width * .058;
                dc.DrawRoundedRectangle(Shade, null, slots[id], r, r);
            }
        }

        dc.DrawRoundedRectangle(Panel, null, tray, 16, 16);
        if (Round is Pyramid pyramid)
        {
            dc.DrawDrawing(Guide);
            int focus = dragging ? pressed : selected >= 0 ? selected : hover;
            if (pyramid.IsExposed(focus) && CardAt(focus) is Card pick)
            {
                int row = Math.Min(pick.Rank, 13 - pick.Rank);
                dc.DrawRoundedRectangle(UI.Ink("#4265ffbc"), null, new Rect(1376, 36 + row * 32, 132, 32), 6, 6);
            }
            if (pyramid.StockCard is Card face && !(dragging && pressed == StockFace))
                CardArt.Draw(dc, slots[StockFace], face, Lit(StockFace));
            else CardArt.Slot(dc, slots[StockFace], CanDraw && !dragging ? "↻" : "", Lit(Stock));
            var color = !CanDraw ? Shade : Lit(Stock) ? UI.Mint : Brushes.White;
            dc.PushTransform(new TranslateTransform(slots[Stock].Left, slots[Stock].Top));
            dc.DrawRoundedRectangle(Lit(Stock) ? UI.Ink("#2565ffbc") : null, new Pen(color, 2), new Rect(9, 1, 62, 101), 7, 7);
            if (pyramid.StockCount > 0) CardArt.Draw(dc, new Rect(25, 10, 30, 40), null);
            dc.PushTransform(new TranslateTransform(19, 58));
            dc.DrawGeometry(color, null, Advance);
            dc.Pop();
            dc.Pop();
        }
        else
        {
            int count = ((TriPeaks)Round).StockCount;
            if (count == 0) CardArt.Slot(dc, slots[Stock], "×");
            for (int i = count - 1; i >= 0; i--)
                CardArt.Draw(dc, Rect.Offset(slots[Stock], -i * FanStep, 0), null, i == 0 && Lit(Stock));
        }
        for (int id = Waste; id <= Previous; id++)
        {
            if (slots[id].IsEmpty) continue;
            var face = id == Waste && flight is { Remove: false } ? flight.Under : CardAt(id);
            if (face is Card card && !(dragging && pressed == id))
                CardArt.Draw(dc, slots[id], card, Lit(id));
            else CardArt.Slot(dc, slots[id]);
        }
        if (flight is Flight f)
        {
            var shift = (f.End.TopLeft - f.Start.TopLeft) * (1 - Math.Pow(1 - t, 3));
            if (f.Remove)
            {
                dc.PushOpacity(Math.Min(1, 2 * (1 - t)));
                shift *= .5;
                if (f.Under is Card partner) CardArt.Draw(dc, Rect.Offset(f.End, -shift), partner);
            }
            var box = Rect.Offset(f.Start, shift);
            box.Offset(0, -Math.Sin(t * Math.PI) * 10);
            if (f.Flip)
                box.Inflate(-box.Width * .48 * (1 - Math.Abs(Math.Cos(t * Math.PI))), 0);
            CardArt.Draw(dc, box, f.Flip && t < .5 ? null : f.Face);
            if (f.Remove) dc.Pop();
        }
        if (dragging)
            CardArt.Draw(dc, Rect.Offset(slots[pressed], current - start), CardAt(pressed), true);
    }

    private bool PlayMove(Play move, Vector offset = default)
    {
        bool draw = move.From == Stock, remove = !draw && Round is Pyramid;
        int to = remove ? move.To : Waste;
        var face = draw ? null : CardAt(move.From);
        var under = to < 0 || draw && Round is Pyramid { TwoWaste: true } ? null : CardAt(to);
        int covered = 0;
        if (Animations && !draw && Round is TriPeaks { FaceUp: false })
            for (int i = 0; i < 18; i++)
                if (!Exposed(i)) covered |= 1 << i;
        if (!Commit(move)) return false;
        if (!Animations || (draw ? CardAt(Waste) : face) is not Card card) return true;
        if (covered != 0)
            for (int i = 0; i < 18; i++)
                if (Exposed(i)) turning |= covered & (1 << i);
        var origin = Rect.Offset(slots[draw && Round is Pyramid ? StockFace : move.From], offset);
        flight = new(origin, to < 0 ? Rect.Offset(origin, 0, -60) : slots[to], card, under, draw && Round is TriPeaks, remove);
        started = Environment.TickCount64;
        timer.Start();
        return true;
    }

    private void EndFlight()
    {
        timer.Stop();
        turning = 0;
        flight = null;
    }

    public override void Down(Point p)
    {
        EndFlight();
        start = current = p;
        pressed = hover = Hit(p);
        if (pressed < 0) selected = -1;
        Refresh();
    }

    public override void Move(Point p)
    {
        current = p;
        if (pressed >= 0 && pressed != Stock && Exposed(pressed) && (p - start).LengthSquared > 25)
            dragging = true;
        int id = dragging ? DropTarget(p) : Hit(p);
        if (!dragging && hover == id) return;
        hover = id;
        Animate();
    }

    public override void Up(Point p)
    {
        int from = pressed, to = dragging ? DropTarget(p) : Hit(p);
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
            PlayMove(play, dragged ? p - start : default);
        }
        else Refresh();
    }

    public override bool KeyDown(Key key)
    {
        if (key == Key.Escape && (selected >= 0 || pressed >= 0)) { Cancel(); Refresh(); return true; }
        if (key != Key.Space || !CanDraw) return false;
        Cancel();
        return PlayMove(new Play(Stock));
    }

    public override void Cancel()
    {
        EndFlight();
        selected = pressed = hover = -1;
        dragging = false;
    }
}
