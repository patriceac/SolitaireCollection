using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SolitaireCollection.Core;

namespace SolitaireCollection.Desktop;

internal sealed class JigsawBoard : Board
{
    private static readonly Brush Recess = new SolidColorBrush(Color.FromRgb(7, 34, 73));
    private static readonly Brush Depth = new SolidColorBrush(Color.FromRgb(21, 48, 77));
    private static readonly Brush Shadow = new SolidColorBrush(Color.FromArgb(110, 0, 7, 26));
    private static readonly Brush Guide = new SolidColorBrush(Color.FromArgb(78, 93, 255, 190));
    private static readonly Pen Rim = new(new SolidColorBrush(Color.FromRgb(137, 199, 245)), 2);
    private static readonly Pen Seam = new(new SolidColorBrush(Color.FromArgb(118, 3, 17, 40)), 1.1);
    private static readonly Pen Shine = new(new SolidColorBrush(Color.FromArgb(129, 255, 255, 255)), 1.5);
    private static readonly Pen Grid = new(new SolidColorBrush(Color.FromArgb(30, 205, 235, 255)), 1);
    private static readonly Pen Accent = new(new SolidColorBrush(Color.FromRgb(101, 255, 188)), 3);
    private static readonly Pen Glow = new(Guide, 8);

    private Jigsaw Game => (Jigsaw)Round;
    private readonly ImageSource picture;
    private readonly Rect frame;
    private readonly double sx, sy;
    private readonly Geometry[] cuts;
    private readonly Drawing[] faces;
    private readonly List<int> order;
    private bool preview;
    private int held = -1, selected = -1, hover = -1;
    private Point start;
    private Play? drag;

    public JigsawBoard(Session session, Words words) : base(session, words)
    {
        var game = Game;
        picture = Art.Puzzle(session.Seed);
        // Keep the landscape image at 3:2, including the 4-by-3 beginner puzzle.
        double ratio = 1.5 * game.Rows / game.Columns;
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
    public override IEnumerable<BoardTool> Tools => [new BoardTool(Label.Preview, TogglePreview, preview)];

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
        dc.DrawRoundedRectangle(Recess, Rim, Rect.Inflate(frame, 7, 7), 8, 8);
        if (game.IsWon || preview)
        {
            dc.PushOpacity(game.IsWon ? 1 : .53);
            dc.DrawImage(picture, frame);
            dc.Pop();
            if (game.IsWon) return;
        }

        int hinted = Hint is Play hint ? Group(hint.From) : -1;
        int active = Group(held >= 0 ? held : selected);
        var delta = drag is Play move
            ? new Vector((move.To - game.Pieces[held].X) * sx, (move.Index - game.Pieces[held].Y) * sy)
            : default;
        foreach (var piece in game.Pieces)
        {
            var pos = Solved(piece.Id);
            dc.PushTransform(new TranslateTransform(pos.X, pos.Y));
            if (piece.Placed) dc.DrawDrawing(faces[piece.Id]);
            else if (piece.Group == hinted) dc.DrawGeometry(Guide, Accent, cuts[piece.Id]);
            else dc.DrawGeometry(null, Grid, cuts[piece.Id]);
            dc.Pop();
        }

        // Lift the entire connected group, with all shadows behind the joined picture.
        foreach (bool lifted in new[] { false, true })
        foreach (bool shadow in new[] { true, false })
        foreach (int id in order)
        {
            var piece = game.Pieces[id];
            if (piece.Placed || (piece.Group == active) != lifted) continue;
            var pos = At(piece.X, piece.Y);
            if (lifted) pos += delta;
            dc.PushTransform(new TranslateTransform(pos.X, pos.Y));
            if (shadow)
            {
                dc.PushTransform(new TranslateTransform(lifted ? 5 : 2, lifted ? 9 : 5));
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
                    dc.DrawGeometry(null, Accent, cuts[id]);
                }
                else if (piece.Group == Group(hover)) dc.DrawGeometry(null, Rim, cuts[id]);
            }
            dc.Pop();
        }
    }

    private int Hit(Point p)
    {
        for (int i = order.Count - 1; i >= 0; i--)
        {
            var piece = Game.Pieces[order[i]];
            if (piece.Placed) continue;
            var origin = At(piece.X, piece.Y);
            var local = new Point(p.X - origin.X, p.Y - origin.Y);
            var shape = cuts[piece.Id];
            if (shape.Bounds.Contains(local) && shape.FillContains(local)) return piece.Id;
        }
        return -1;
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
