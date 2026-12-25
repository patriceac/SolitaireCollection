namespace SolitaireCollection.Core;

// Each edge is +1 for a tab, -1 for a socket or 0 for a flat border.
public readonly record struct JigsawPiece(int Id, int X, int Y, int Group, bool Placed,
                                         int Left, int Top, int Right, int Bottom)
{
    public bool IsEdge => Left == 0 || Top == 0 || Right == 0 || Bottom == 0;
}

public sealed class Jigsaw : IRound
{
    public const int Size = 1000, Tab = 200, Snap = 180, Square = 3;
    private readonly JigsawPiece[] pieces;
    public IReadOnlyList<JigsawPiece> Pieces { get; }
    public int Columns { get; }
    public int Rows { get; }
    public int Width => Columns * Size;
    public int Height => Rows * Size;

    // Inclusive limits of a single piece's top-left. Leave Tab around the workspace when rendering.
    public int MinX { get; }
    public int MinY { get; }
    public int MaxX => Width - Size - MinX;
    public int MaxY => Height - Size - MinY;
    public int PlacedCount => pieces.Count(p => p.Placed);
    public bool EdgesComplete => !pieces.Any(p => p.IsEdge && !p.Placed);
    public int Score => PlacedCount * 10;
    public bool IsWon => PlacedCount == pieces.Length;
    public bool IsLost => false;

    public Jigsaw(int seed, int option = 0)
    {
        (Columns, Rows) = option switch
        {
            0 => (4, 3), 1 => (6, 4), 2 => (9, 6), Square => (7, 7),
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
        pieces = new JigsawPiece[Columns * Rows];
        Pieces = Array.AsReadOnly(pieces);
        const int pitch = Size + 2 * Tab + 100;
        int wingColumns = Columns / 2;
        int wingRows = (pieces.Length / 2 + wingColumns - 1) / wingColumns;
        MinX = option == Square ? -7500 : -pitch * wingColumns;
        int workspaceHeight = (Width - 2 * MinX + 2 * Tab) * 9 / 16;
        MinY = option == Square ? -1600 : (Height - workspaceHeight) / 2 + Tab;

        var rng = new Random(seed);
        var slots = Enumerable.Range(0, pieces.Length).ToArray();
        rng.Shuffle(slots);
        int Edge() => rng.Next(2) * 2 - 1;
        (int X, int Y) Position(int index)
        {
            if (option == Square)
            {
                // Five pieces across the top, four below and twenty on either side.
                // Vary the spacing without letting neighboring tabs overlap.
                if (index >= 45) return (300 + (index - 45) * 1800, MaxY);
                if (index >= 40) return ((index - 40) * pitch, MinY);
                int gap = 1650 + index / 2 % 4 * 1850 + rng.Next(-150, 151);
                return (index % 2 == 0 ? -gap : Width - Size + gap,
                    -1200 + index / 8 * 2100 + rng.Next(-230, 231));
            }
            int slot = index / 2;
            int distance = (slot % wingColumns + 1) * pitch;
            return (index % 2 == 0 ? -distance : Width - Size + distance,
                MinY + (slot / wingColumns) * (MaxY - MinY) / (wingRows - 1));
        }
        for (int id = 0; id < pieces.Length; id++)
        {
            var (x, y) = Position(slots[id]);
            pieces[id] = new(id, x, y, id, false,
                id % Columns == 0 ? 0 : -pieces[id - 1].Right,
                id < Columns ? 0 : -pieces[id - Columns].Bottom,
                id % Columns == Columns - 1 ? 0 : Edge(),
                id >= pieces.Length - Columns ? 0 : Edge());
        }
    }

    public int SolvedX(int id) => id % Columns * Size;
    public int SolvedY(int id) => id / Columns * Size;

    public (int MinX, int MinY, int MaxX, int MaxY) Bounds(int id)
    {
        var anchor = pieces[id];
        int left = MinX, top = MinY, right = MaxX, bottom = MaxY;
        foreach (var p in pieces)
        {
            if (p.Group != anchor.Group) continue;
            left = Math.Max(left, MinX + anchor.X - p.X);
            right = Math.Min(right, MaxX + anchor.X - p.X);
            top = Math.Max(top, MinY + anchor.Y - p.Y);
            bottom = Math.Min(bottom, MaxY + anchor.Y - p.Y);
        }
        return (left, top, right, bottom);
    }

    public bool CanPlay(Play action)
    {
        var (id, x, y) = action;
        if ((uint)id >= pieces.Length || pieces[id].Placed) return false;
        var bounds = Bounds(id);
        return x >= bounds.MinX && x <= bounds.MaxX && y >= bounds.MinY && y <= bounds.MaxY &&
               (pieces[id].X != x || pieces[id].Y != y);
    }

    // Connected pieces have an identical translation from the solved frame.
    private (int X, int Y) Offset(JigsawPiece p) => (p.X - SolvedX(p.Id), p.Y - SolvedY(p.Id));

    private IEnumerable<JigsawPiece> Neighbors(int group)
    {
        foreach (var p in pieces)
        {
            if (p.Group != group) continue;
            int id = p.Id;
            if (id % Columns > 0) yield return pieces[id - 1];
            if (id % Columns < Columns - 1) yield return pieces[id + 1];
            if (id >= Columns) yield return pieces[id - Columns];
            if (id + Columns < pieces.Length) yield return pieces[id + Columns];
        }
    }

    public Play? SnapTarget(Play action)
    {
        if (!CanPlay(action)) return null;
        var (id, x, y) = action;
        int group = pieces[id].Group;
        int dx = x - SolvedX(id), dy = y - SolvedY(id);
        if (dx * dx + dy * dy <= Snap * Snap) return new(id, SolvedX(id), SolvedY(id));
        Play? snap = null;
        int best = Snap * Snap + 1;
        var bounds = Bounds(id);
        foreach (var other in Neighbors(group))
        {
            if (other.Group == group) continue;
            var (ox, oy) = Offset(other);
            int distance = (dx - ox) * (dx - ox) + (dy - oy) * (dy - oy);
            int ax = SolvedX(id) + ox, ay = SolvedY(id) + oy;
            if (distance >= best || ax < bounds.MinX || ax > bounds.MaxX ||
                ay < bounds.MinY || ay > bounds.MaxY) continue;
            best = distance;
            snap = new(id, ax, ay);
        }
        return snap;
    }

    public bool TryPlay(Play action)
    {
        if (!CanPlay(action)) return false;
        var (id, x, y) = SnapTarget(action) ?? action;
        int group = pieces[id].Group;
        var target = (X: x - SolvedX(id), Y: y - SolvedY(id));
        var joined = Neighbors(group).Where(p => Offset(p) == target).Select(p => p.Group).ToHashSet();
        joined.Add(group);
        foreach (var p in pieces)
            if (joined.Contains(p.Group))
                pieces[p.Id] = p with { X = SolvedX(p.Id) + target.X, Y = SolvedY(p.Id) + target.Y,
                                        Group = group, Placed = target == (0, 0) };
        return true;
    }

    public Play? Hint()
    {
        bool border = !EdgesComplete;
        foreach (var p in pieces)
            if (!p.Placed && (!border || p.IsEdge)) return new Play(p.Id, SolvedX(p.Id), SolvedY(p.Id));
        return null;
    }
}
