using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SolitaireCollection.Core;

namespace SolitaireCollection.Desktop;

internal sealed class JigsawBoard : Board
{
    private static readonly Brush Recess = UI.Ink("#1DFFF9E7"), Depth = UI.Ink("#77685B"),
        Shadow = UI.Ink("#53271E13"), Guide = UI.Ink("#6300C395");
    private static readonly Pen Rim = new(UI.Ink("#BB9B59"), 2.5);
    private static readonly Pen Seam = new(new SolidColorBrush(Color.FromArgb(118, 3, 17, 40)), 1.1);
    private static readonly Pen Shine = new(new SolidColorBrush(Color.FromArgb(129, 255, 255, 255)), 1.5);
    private static readonly Pen Accent = new(UI.Ink("#008D71"), 3);
    private static readonly Pen Glow = new(Guide, 8);

    private Jigsaw Game => (Jigsaw)Round;
    private readonly ImageSource picture;
    private readonly Rect frame;
    private readonly double sx, sy;
    private readonly Geometry[] cuts;
    private readonly Drawing[] faces;
    private readonly List<int> order;
    private bool preview, edges;
    private int held = -1, selected = -1, hover = -1;
    private Point start;
    private Play? drag;

    public JigsawBoard(Session session, Words words) : base(session, words)
    {
        var game = Game;
        var image = (BitmapSource)Art.Puzzle(session.Seed);
        if (session.Option == Jigsaw.Square)
        {
            int side = Math.Min(image.PixelWidth, image.PixelHeight);
            image = new CroppedBitmap(image, new Int32Rect((image.PixelWidth - side) / 2,
                (image.PixelHeight - side) / 2, side, side));
            image.Freeze();
        }
        picture = image;
        double ratio = (double)image.PixelWidth / image.PixelHeight * game.Rows / game.Columns;
        double width = game.MaxX - game.MinX + Jigsaw.Size + 2 * Jigsaw.Tab;
        double height = game.MaxY - game.MinY + Jigsaw.Size + 2 * Jigsaw.Tab;
        sy = Math.Min(1550 / (width * ratio), 716 / height);
        sx = sy * ratio;
        frame = new Rect(800 - game.Width * sx / 2, 380 - game.Height * sy / 2,
                         game.Width * sx, game.Height * sy);
        order = Enumerable.Range(0, game.Pieces.Count).ToList();
        cuts = game.Pieces.Select(Outline).ToArray();
        faces = game.Pieces.Select(CutImage).ToArray();
    }

    public override string Status => $"{Words[Label.Pieces]} {Game.PlacedCount} / {Game.Pieces.Count}";
    public override IEnumerable<BoardTool> Tools =>
        [new BoardTool(Label.Edges, ToggleEdges, edges && !Game.EdgesComplete, !Game.EdgesComplete),
         new BoardTool(Label.Preview, TogglePreview, preview)];

    private void ToggleEdges()
    {
        Cancel();
        edges = !edges;
        Refresh();
    }

    // Include interior pieces already attached to an outside edge.
    private HashSet<int>? EdgeGroups() => edges && !Game.EdgesComplete
        ? Game.Pieces.Where(p => !p.Placed && p.IsEdge).Select(p => p.Group).ToHashSet() : null;

    private void TogglePreview()
    {
        preview = !preview;
        Refresh();
    }

    private Geometry Outline(JigsawPiece piece)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(new Point(0, 0), true, true);
            Edge(0, 0, 1, 0, piece.Top);
            Edge(1, 0, 0, 1, piece.Right);
            Edge(1, 1, -1, 0, piece.Bottom);
            Edge(0, 1, 0, -1, piece.Left);

            // Clockwise travel with an outward normal. Mirrored curves share the exact same seam.
            void Edge(int x, int y, int dx, int dy, int sign)
            {
                Point At(double along, double outwards) => new(
                    (x + dx * along + dy * sign * outwards) * Jigsaw.Size * sx,
                    (y + dy * along - dx * sign * outwards) * Jigsaw.Size * sy);
                if (sign == 0) { path.LineTo(At(1, 0), true, false); return; }
                path.BezierTo(At(.175, 0), At(.286, -.025), At(.393, -.008), true, true);
                path.BezierTo(At(.445, 0), At(.425, .032), At(.394, .072), true, true);
                path.BezierTo(At(.345, .135), At(.4, .2), At(.5, .2), true, true);
                path.BezierTo(At(.6, .2), At(.655, .135), At(.606, .072), true, true);
                path.BezierTo(At(.575, .032), At(.555, 0), At(.607, -.008), true, true);
                path.BezierTo(At(.714, -.025), At(.825, 0), At(1, 0), true, false);
            }
        }
        shape.Freeze();
        return shape;
    }

    private Drawing CutImage(JigsawPiece p)
    {
        var cut = cuts[p.Id];
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.PushClip(cut);
            // Clip the whole image, so each tab carries the pixels from the neighboring cell.
            dc.DrawImage(picture, new Rect(-Game.SolvedX(p.Id) * sx, -Game.SolvedY(p.Id) * sy,
                                           frame.Width, frame.Height));
            dc.PushTransform(new TranslateTransform(.8, 1));
            dc.DrawGeometry(null, Shine, cut);
            dc.Pop();
            dc.PushTransform(new TranslateTransform(-.8, -1));
            dc.DrawGeometry(null, Seam, cut);
            dc.Pop();
            dc.Pop();
            dc.DrawGeometry(null, Seam, cut);
        }
        if (drawing.CanFreeze) drawing.Freeze();
        return drawing;
    }

    private int Group(int id) => id < 0 ? -1 : Game.Pieces[id].Group;
    private Point At(int x, int y) => new(frame.Left + x * sx, frame.Top + y * sy);
    private Point Solved(int id) => At(Game.SolvedX(id), Game.SolvedY(id));

    public override void Draw(DrawingContext dc)
    {
        var game = Game;
        dc.DrawRectangle(Recess, Rim, Rect.Inflate(frame, 3, 3));
        if (game.IsWon || preview)
        {
            dc.PushOpacity(game.IsWon ? 1 : .53);
            dc.DrawImage(picture, frame);
            dc.Pop();
            if (game.IsWon) return;
        }

        int hinted = Hint is Play hint ? Group(hint.From) : -1;
        int active = Group(held >= 0 ? held : selected);
        if (active < 0) active = hinted;
        var visible = EdgeGroups();
        var snap = drag is Play drop ? game.SnapTarget(drop) : null;
        var delta = (snap ?? drag) is Play move
            ? new Vector((move.To - game.Pieces[held].X) * sx, (move.Index - game.Pieces[held].Y) * sy)
            : default;
        foreach (var piece in game.Pieces)
        {
            if (!piece.Placed && piece.Group != hinted) continue;
            var pos = Solved(piece.Id);
            dc.PushTransform(new TranslateTransform(pos.X, pos.Y));
            if (piece.Placed) dc.DrawDrawing(faces[piece.Id]);
            else dc.DrawGeometry(Guide, Accent, cuts[piece.Id]);
            dc.Pop();
        }

        // Lift the entire connected group, with all shadows behind the joined picture.
        foreach (bool lifted in new[] { false, true })
        foreach (bool shadow in new[] { true, false })
        foreach (int id in order)
        {
            var piece = game.Pieces[id];
            if (piece.Placed || (piece.Group == active) != lifted || visible?.Contains(piece.Group) == false) continue;
            var pos = At(piece.X, piece.Y);
            if (lifted) pos += delta;
            dc.PushTransform(new TranslateTransform(pos.X, pos.Y));
            if (shadow)
            {
                bool raised = lifted && snap == null;
                dc.PushTransform(new TranslateTransform(raised ? 5 : 2, raised ? 9 : 5));
                dc.DrawGeometry(Shadow, null, cuts[id]);
                dc.Pop();
                dc.PushTransform(new TranslateTransform(0, 2.6));
                dc.DrawGeometry(Depth, Seam, cuts[id]);
                dc.Pop();
            }
            else
            {
                dc.DrawDrawing(faces[id]);
                if (piece.Group == hinted || lifted)
                {
                    dc.DrawGeometry(null, Glow, cuts[id]);
                    dc.DrawGeometry(null, lifted && snap.HasValue ? new Pen(Brushes.White, 2) : Accent, cuts[id]);
                }
                else if (piece.Group == Group(hover)) dc.DrawGeometry(null, Accent, cuts[id]);
            }
            dc.Pop();
        }
    }

    private int Hit(Point p)
    {
        var visible = EdgeGroups();
        int top = -1;
        for (int i = order.Count - 1; i >= 0; i--)
        {
            var piece = Game.Pieces[order[i]];
            if (piece.Placed || visible?.Contains(piece.Group) == false) continue;
            var origin = At(piece.X, piece.Y);
            var local = new Point(p.X - origin.X, p.Y - origin.Y);
            var shape = cuts[piece.Id];
            if (!shape.Bounds.Contains(local) || !shape.FillContains(local)) continue;
            if (Hint is not Play hint || piece.Group == Group(hint.From)) return piece.Id;
            if (top < 0) top = piece.Id;
        }
        return top;
    }

    public override void Down(Point p)
    {
        start = p;
        held = Hit(p);
        if (held >= 0)
        {
            int group = Group(held);
            order.RemoveAll(id => Group(id) == group);
            order.AddRange(Game.Pieces.Where(piece => piece.Group == group).Select(piece => piece.Id));
        }
        Refresh();
    }

    private Play DragTo(Point p)
    {
        var piece = Game.Pieces[held];
        var b = Game.Bounds(held);
        int x = Math.Clamp(piece.X + (int)Math.Round((p.X - start.X) / sx), b.MinX, b.MaxX);
        int y = Math.Clamp(piece.Y + (int)Math.Round((p.Y - start.Y) / sy), b.MinY, b.MaxY);
        return new Play(held, x, y);
    }

    public override void Move(Point p)
    {
        if (held >= 0)
        {
            if (drag == null && (p - start).LengthSquared < 16) return;
            drag = DragTo(p);
        }
        else
        {
            int id = Hit(p);
            if (id == hover) return;
            hover = id;
        }
        Refresh();
    }

    public override void Up(Point p)
    {
        Play? move = null;
        if (held >= 0 && (drag.HasValue || (p - start).LengthSquared >= 16)) move = DragTo(p);
        else if (held < 0 && selected >= 0 && frame.Contains(start) && frame.Contains(p))
        {
            int col = Math.Min(Game.Columns - 1, (int)((p.X - frame.X) / (sx * Jigsaw.Size)));
            int row = Math.Min(Game.Rows - 1, (int)((p.Y - frame.Y) / (sy * Jigsaw.Size)));
            move = new Play(selected, col * Jigsaw.Size, row * Jigsaw.Size);
        }
        selected = move == null && selected != held ? held : -1;
        held = hover = -1;
        drag = null;
        if (move is not Play action || !Commit(action)) Refresh();
    }

    public override bool KeyDown(Key key)
    {
        if (key == Key.Escape && (held >= 0 || selected >= 0)) { Cancel(); Animate(); return true; }
        if (key != Key.Space) return false;
        TogglePreview();
        return true;
    }

    public override void Cancel()
    {
        held = selected = hover = -1;
        drag = null;
    }
}
