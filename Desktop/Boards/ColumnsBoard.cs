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

internal sealed class ColumnsBoard : Board
{
    private readonly record struct Tile(int Id, int Index, Rect Box, Card? Face = null,
        string? Empty = null, double Strip = 0);
    private readonly record struct Flight(Tile Target, Rect Start, int Delay, bool Flip);
    private const string Suits = "♣♦♥♠";
    private readonly int columns, stock;
    private readonly double width, height, pitch;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch watch = new();
    private readonly List<Flight> flights = [];
    private List<Tile> layout, backdrop = [];
    private Tile? pressed, selected, hover;
    private Point down, current;
    private bool dragging, blockedDeal, finishing;
    private int duration;

    public ColumnsBoard(Session session, Words words) : base(session, words)
    {
        (columns, stock, width, pitch) = Round switch
        {
            Klondike => (7, Klondike.Stock, 161d, 204d),
            FreeCell => (8, -1, 147d, 183d),
            _ => (10, Spider.Stock, 128.8, 154d)
        };
        height = width / CardArt.Aspect;
        layout = Layout();
        timer.Tick += (_, _) =>
        {
            if (watch.ElapsedMilliseconds < duration) { Animate(); return; }
            EndFlight();
            if (finishing && AutoFinishStep() is Play step) MakeMove(step);
            else finishing = false;
            Refresh();
        };
    }

    public override bool Busy => finishing;

    public override string Status => Round switch
    {
        Spider when blockedDeal => Words[Label.EmptyColumn],
        Spider s => $"{Words[Label.Complete]} {s.CompletedRuns} / 8",
        FreeCell f => $"{Words[Label.Remaining]} {52 - Enumerable.Range(12, 4).Sum(i => f.Pile(i).Count)}",
        Klondike k => $"{Words[Label.Pass]} {k.Passes + 1}" + (k.Vegas ? $" / {k.DrawCount}" : ""),
        _ => ""
    };

    public Play? AutoFinishStep() => Round switch
    {
        Klondike k => k.AutoFinishStep(),
        FreeCell f => f.AutoFinishStep(),
        _ => null
    };

    public override IEnumerable<BoardTool> Tools => (Round is Spider) ? [] :
        [new BoardTool(Label.Finish, Finish, finishing, !finishing && AutoFinishStep().HasValue)];

    private void Finish()
    {
        Cancel();
        if (Animations && AutoFinishStep() is Play first)
        {
            finishing = true;
            MakeMove(first);
        }
        else while (AutoFinishStep() is Play step && Commit(step)) { }
    }

    private IReadOnlyList<Card> Pile(int id) => Round switch
    {
        Klondike k => k.Pile(id), FreeCell f => f.Pile(id), _ => ((Spider)Round).Pile(id)
    };

    private bool Legal(Play move) => Round switch
    {
        Klondike k => k.CanPlay(move), FreeCell f => f.CanPlay(move), _ => ((Spider)Round).CanPlay(move)
    };

    private Play? Tap(Tile tile) => Round switch
    {
        Klondike k => k.Tap(tile.Id, tile.Index),
        FreeCell f => f.Tap(tile.Id, tile.Index),
        _ => ((Spider)Round).Tap(tile.Id, tile.Index)
    };

    private Rect Row(int col, double y = 14) =>
        new(800 + (col - (columns - 1) * .5) * pitch - width / 2, y, width, height);

    private List<Tile> Layout(Tile? lift = null)
    {
        var tiles = new List<Tile>(64);
        int Count(int id, int count) => lift?.Id == id ? lift.Value.Index : count;
        void Top(int id, int col, string label = "")
        {
            var cards = Pile(id);
            int n = Count(id, cards.Count);
            tiles.Add(n == 0 ? new(id, -1, Row(col), Empty: label) : new(id, n - 1, Row(col), cards[n - 1]));
        }
        if (stock >= 0)
        {
            int n = Pile(stock).Count;
            tiles.Add(new(stock, n - 1, Row(0), Empty: n > 0 ? null : Legal(new(stock)) ? "↻" : "×"));
        }
        if (Round is Klondike k)
        {
            var waste = k.Pile(Klondike.Waste);
            int n = Count(Klondike.Waste, waste.Count), first = Math.Max(0, n - k.DrawCount);
            if (n == 0) tiles.Add(new(Klondike.Waste, -1, Row(1), Empty: ""));
            for (int i = first; i < n; i++)
                tiles.Add(new(Klondike.Waste, i, Rect.Offset(Row(1), (i - first) * width * .27, 0), waste[i]));
            for (int i = 0; i < 4; i++) Top(Klondike.Foundation + i, 3 + i, Suits[i].ToString());
        }
        else if (Round is FreeCell)
        {
            for (int i = 0; i < 4; i++) Top(FreeCell.Cell + i, i);
            for (int i = 0; i < 4; i++) Top(FreeCell.Foundation + i, 4 + i, Suits[i].ToString());
        }
        else if (Round is Spider spider)
        {
            var done = spider.Completed;
            for (int i = 0; i < 8; i++)
                tiles.Add(i < done.Count ? new(-2, i, Row(2 + i), new Card(done[i], 13))
                    : new(-2, i, Row(2 + i), Empty: "K"));
        }

        for (int id = 0; id < columns; id++)
        {
            var cards = Pile(id);
            int n = Count(id, cards.Count);
            var box = Row(id, height + 38);
            if (n == 0) { tiles.Add(new(id, -1, box, Empty: Round is Klondike ? "K" : "")); continue; }
            int hidden = Round switch { Klondike g => g.Hidden(id), Spider s => s.Hidden(id), _ => 0 };
            double space = 742 - box.Bottom;
            int open = Math.Max(0, cards.Count - hidden - 1);
            double step = Math.Min(width * .36, (space - hidden * width * .065) / Math.Max(1, open));
            double backStep = Math.Min(width * .11, (space - step * open) / Math.Max(1, hidden));
            for (int i = 0; i < n; i++)
            {
                double gap = i < hidden ? backStep : step;
                tiles.Add(new(id, i, box, i < hidden ? null : cards[i], Strip: i == n - 1 ? 0 : gap));
                box.Offset(0, gap);
            }
        }
        return tiles;
    }

    private double Spread => Round is Spider ? Math.Max(0, Pile(stock).Count / 10 - 1) * width * .225 : 0;

    private Tile? Hit(Point point)
    {
        for (int i = layout.Count - 1; i >= 0; i--)
        {
            var tile = layout[i];
            if (tile.Id < 0) continue;
            var area = tile.Box;
            if (tile.Id == stock) area.Width += Spread;
            if (area.Contains(point)) return tile;
        }
        return null;
    }

    private Play? Transfer(Tile? source, Tile? target)
    {
        if (source is not Tile a || target is not Tile b || a.Id == stock) return null;
        var move = new Play(a.Id, b.Id, a.Index);
        return Legal(move) ? move : null;
    }

    private Play? Drop(Point point)
    {
        if (pressed is not Tile source) return null;
        if (Transfer(source, Hit(point)) is Play direct) return direct;
        var box = Rect.Offset(source.Box, point - down);
        double best = width * height * .14;
        Play? result = null;
        foreach (var target in layout)
        {
            if (target.Strip > 0 || target.Id < 0) continue;
            var overlap = Rect.Intersect(box, target.Box);
            if (overlap.IsEmpty || overlap.Width * overlap.Height <= best ||
                Transfer(source, target) is not Play move) continue;
            best = overlap.Width * overlap.Height;
            result = move;
        }
        return result;
    }

    public override void Draw(DrawingContext dc)
    {
        if (flights.Count > 0)
        {
            foreach (var tile in backdrop) Paint(dc, tile, false);
            foreach (var flight in flights)
            {
                double t = Math.Clamp((watch.Elapsed.TotalMilliseconds - flight.Delay) / (finishing ? 92 : 165), 0, 1);
                double ease = 1 - Math.Pow(1 - t, 3);
                var target = flight.Target;
                var box = Rect.Offset(target.Box, (flight.Start.TopLeft - target.Box.TopLeft) * (1 - ease));
                box.Offset(0, -Math.Sin(t * Math.PI) * 9);
                if (flight.Flip)
                {
                    double w = width * Math.Max(.05, Math.Abs(Math.Cos(Math.PI * t)));
                    box = new Rect(box.X + (width - w) / 2, box.Y, w, box.Height);
                }
                Paint(dc, target with { Box = box, Face = flight.Flip && t < .5 ? null : target.Face }, false);
            }
            return;
        }
        layout = Layout();
        var active = dragging ? pressed : selected;
        int? targetId = (dragging ? Drop(current) : Transfer(selected, hover))?.To;
        foreach (var tile in dragging ? Layout(pressed) : layout)
        {
            bool lit = tile.Strip == 0 && tile.Id == targetId ||
                active is Tile a && tile.Id == a.Id && tile.Index >= a.Index ||
                blockedDeal && tile.Id >= 0 && tile.Id < columns && tile.Empty != null ||
                Hint is Play h && (tile.Id == h.From && tile.Index >= h.Index || tile.Id == h.To && tile.Strip == 0);
            if (!dragging && selected == null && hover == tile && tile.Id >= 0)
                lit |= tile.Id == stock ? Legal(new(stock)) : tile.Face != null && Tap(tile) != null;
            Paint(dc, tile, lit);
        }
        if (dragging && pressed is Tile source)
            foreach (var tile in layout)
                if (tile.Id == source.Id && tile.Index >= source.Index)
                    Paint(dc, tile with { Box = Rect.Offset(tile.Box, current - down) }, true);
    }

    private void Paint(DrawingContext dc, Tile tile, bool lit)
    {
        if (tile.Empty != null) CardArt.Slot(dc, tile.Box, tile.Empty, lit);
        else if (tile.Id == stock)
        {
            bool spider = Round is Spider;
            int count = spider ? (tile.Index + 1) / 10 : tile.Index + 1;
            int layers = spider ? count - 1 : Math.Min(3, (count - 1) / 5);
            for (int i = layers; i > 0; i--)
                CardArt.Draw(dc, Rect.Offset(tile.Box, spider ? i * width * .225 : -i * 2, spider ? 0 : i * 1.2), null);
            CardArt.Draw(dc, tile.Box, null, lit);
            var center = new Point(tile.Box.Left + width / 2, tile.Box.Bottom - 11);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(10, 40, 85)),
                new Pen(new SolidColorBrush(Color.FromRgb(148, 212, 255)), 1.6),
                new Rect(center.X - 23, center.Y - 15, 46, 30), 15, 15);
            var text = new FormattedText(count.ToString(CultureInfo.CurrentCulture), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 19, Brushes.White, 1);
            dc.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2 - 1));
        }
        else if (tile.Strip > 0 && tile.Face is Card card) CardArt.Stack(dc, tile.Box, card, tile.Strip, lit);
        else CardArt.Draw(dc, tile.Box, tile.Face, lit);
    }

    private void MakeMove(Play move, Vector offset = default)
    {
        var before = Layout();
        int start = move.To >= 0 ? Pile(move.To).Count : 0;
        pressed = selected = hover = null;
        dragging = blockedDeal = false;
        if (!Commit(move)) { finishing = false; Refresh(); return; }
        layout = Layout();
        if (!Animations) return;
        var destinations = new HashSet<int>();
        foreach (var tile in layout)
        {
            if (tile.Id < 0 || tile.Empty != null) continue;
            Rect origin;
            if (move.From == stock)
            {
                if (Round is Klondike && tile.Id != Klondike.Waste ||
                    Round is Spider && (tile.Id >= columns || tile.Strip > 0)) continue;
                if (before.Any(t => t.Id == tile.Id && t.Index >= tile.Index)) continue;
                origin = Row(0);
            }
            else
            {
                if (tile.Id != move.To || tile.Index < start) continue;
                var old = before.First(t => t.Id == move.From && t.Index == move.Index + tile.Index - start);
                origin = Rect.Offset(old.Box, offset);
            }
            destinations.Add(tile.Id);
            flights.Add(new(tile, origin, move.From == stock ? flights.Count * 17 : 0, move.From == stock));
        }
        if (flights.Count == 0) { finishing = false; return; }
        backdrop = layout.Where(t => !destinations.Contains(t.Id)).Concat(before.Where(t => destinations.Contains(t.Id))).ToList();
        duration = (finishing ? 92 : 165) + flights[^1].Delay;
        watch.Restart();
        timer.Start();
        Animate();
    }

    public override void Down(Point p)
    {
        EndFlight();
        blockedDeal = finishing = false;
        layout = Layout();
        down = current = p;
        pressed = hover = Hit(p);
        if (pressed == null) selected = null;
        Refresh();
    }

    public override void Move(Point p)
    {
        current = p;
        if (!dragging && pressed is Tile { Face: not null } t && (p - down).LengthSquared > 25 && Tap(t).HasValue)
            dragging = true;
        var next = Hit(p);
        if (!dragging && next == hover) return;
        hover = next;
        Animate();
    }

    public override void Up(Point p)
    {
        if (dragging)
        {
            if (Drop(p) is Play move) { MakeMove(move, p - down); return; }
            selected = null;
        }
        else if (pressed is Tile from && Hit(p) is Tile to && from.Id == to.Id)
        {
            if (from.Id == stock) { Deal(); return; }
            if (Transfer(selected, to) is Play move) { MakeMove(move); return; }
            var tap = from.Face == null ? null : Tap(from);
            if (SingleClick && tap is Play smart) { MakeMove(smart); return; }
            selected = tap.HasValue && selected != from ? from : null;
        }
        pressed = null;
        dragging = false;
        Refresh();
    }

    private void Deal()
    {
        Cancel();
        if (Legal(new(stock))) MakeMove(new(stock));
        else
        {
            blockedDeal = Round is Spider && Pile(stock).Count > 0;
            Refresh();
        }
    }

    public override bool KeyDown(Key key)
    {
        if (key == Key.Space && stock >= 0) { Deal(); return true; }
        if (key == Key.Escape && (selected.HasValue || dragging || finishing)) { Cancel(); Refresh(); return true; }
        return false;
    }

    private void EndFlight()
    {
        timer.Stop();
        watch.Reset();
        flights.Clear();
        backdrop.Clear();
    }

    public override void Cancel()
    {
        EndFlight();
        pressed = selected = hover = null;
        dragging = blockedDeal = finishing = false;
    }
}
