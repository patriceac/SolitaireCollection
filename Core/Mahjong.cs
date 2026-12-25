namespace SolitaireCollection.Core;

// Face is the offset within the Mahjong Tiles Unicode block starting at U+1F000.
public readonly record struct MahjongTile(int Id, double X, double Y, int Z, int Face);

public sealed class Mahjong : IRound
{
    public const int Turtle = 3;
    public static readonly Play Shuffle = new(-1);
    private readonly Random random;
    private readonly MahjongTile[] tiles;
    private readonly (int[] Above, int[] Left, int[] Right)[] neighbors;
    private readonly bool[] removed = new bool[144];
    private readonly Play[] firstRoute;
    private Play[] route;

    public IReadOnlyList<MahjongTile> Tiles { get; }
    public int Width { get; }
    public int Height { get; }
    public int Remaining { get; private set; } = 144;
    public int Matches
    {
        get
        {
            Span<int> seen = stackalloc int[36];
            seen.Clear();
            int pairs = 0;
            // Each free tile can pair with every earlier free tile in its family.
            foreach (var tile in tiles)
                if (IsFree(tile.Id)) pairs += seen[Family(tile.Face)]++;
            return pairs;
        }
    }
    public int Shuffles { get; private set; }
    public int Score => Math.Max(0, (144 - Remaining) * 5 - Shuffles * 25);
    public bool IsWon => Remaining == 0;
    public bool IsLost => false; // A blocked position can always be reshuffled.

    public Mahjong(int seed, int option = 0)
    {
        random = new Random(seed);
        int[][] widths = option switch
        {
            0 => [[8,12,14,14,14,14,12,8], [0,4,8,8,8,8,4,0], [0,0,0,4,4,0,0,0]],
            1 => [[8,10,12,14,14,12,10,8], [0,6,8,10,10,8,6,0], [0,0,0,4,4,0,0,0]],
            2 => [[4,8,12,16,16,16,12,8,4], [0,0,4,8,12,8,4,0,0], [0,0,0,2,6,2,0,0,0], [0,0,0,0,2,0,0,0,0]],
            Turtle => [[12,8,10,12,12,10,8,12], [0,6,6,6,6,6,6,0], [0,0,4,4,4,4,0,0], [0,0,0,2,2,0,0,0]],
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
        Width = option == Turtle ? 15 : widths[0].Max();
        Height = widths[0].Length;
        var slots = new List<MahjongTile>();
        for (int z = 0; z < widths.Length; z++)
        for (int y = 0; y < Height; y++)
        {
            int count = widths[z][y];
            int gap = option == 1 ? Width - widths[0][y] + 2 * z : 0;
            int start = (Width - count - gap) / 2;
            for (int i = 0; i < count; i++)
                slots.Add(new(slots.Count, start + i + (i >= count / 2 ? gap : 0), y, z, 0));
            if (option == Turtle && z == 0 && y == 3)
                foreach (int x in new[] { 0, 13, 14 }) slots.Add(new(slots.Count, x, 3.5, 0, 0));
        }
        if (option == Turtle) slots.Add(new(slots.Count, 6.5, 3.5, 4, 0));
        tiles = slots.ToArray();
        Tiles = Array.AsReadOnly(tiles);
        // Half-offset wings touch two rows, and the cap overlaps four tiles.
        int[] Blocking(MahjongTile t, int side) => tiles.Where(b => Math.Abs(b.Y - t.Y) < 1 &&
            (side == 0 ? b.Z == t.Z + 1 && Math.Abs(b.X - t.X) < 1 : b.Z == t.Z && b.X == t.X + side))
            .Select(b => b.Id).ToArray();
        neighbors = tiles.Select(t => (Blocking(t, 0), Blocking(t, -1), Blocking(t, 1))).ToArray();
        firstRoute = route = PlanPairs() ?? throw new InvalidOperationException("Invalid tile layout.");
        // Four copies of each ordinary tile, four distinct flowers and four distinct seasons.
        Deal(Enumerable.Range(0, 136).Select(i => i / 4).Concat(Enumerable.Range(34, 8)));
    }

    public bool IsRemoved(int id) => (uint)id >= tiles.Length || removed[id];
    public bool IsFree(int id) => (uint)id < tiles.Length && Free(id, removed);
    private bool Free(int id, bool[] gone)
    {
        var (above, left, right) = neighbors[id];
        bool Clear(int[] side)
        {
            foreach (int blocker in side) if (!gone[blocker]) return false;
            return true;
        }
        return !gone[id] && Clear(above) && (Clear(left) || Clear(right));
    }

    private static int Family(int face) => face < 34 ? face : face < 38 ? 34 : 35;
    public bool CanPair(int a, int b) => a != b && IsFree(a) && IsFree(b) &&
        Family(tiles[a].Face) == Family(tiles[b].Face);

    // Pair the single cap with a base tile to leave even layers. Each intact
    // top layer then has at least two open ends until the board is clear.
    private Play[]? PlanPairs()
    {
        var gone = (bool[])removed.Clone();
        var plan = new Play[Remaining / 2];
        Span<int> byLayer = stackalloc int[5];
        for (int i = 0; i < plan.Length; i++)
        {
            var free = tiles.Where(t => Free(t.Id, gone)).ToArray();
            if (free.Length < 2) return null;
            random.Shuffle(free);
            if (tiles[^1].Z == 4 && !gone[^1])
            {
                int edge = Array.FindIndex(free, t => t.Z == 0);
                if (edge >= 0)
                {
                    plan[i] = new Play(tiles[^1].Id, free[edge].Id);
                    gone[^1] = gone[free[edge].Id] = true;
                    continue;
                }
            }
            byLayer.Fill(-1);
            int a = free[0].Id, b = free[1].Id;
            foreach (var tile in free)
            {
                if (byLayer[tile.Z] >= 0)
                {
                    (a, b) = (byLayer[tile.Z], tile.Id);
                    break;
                }
                byLayer[tile.Z] = tile.Id;
            }
            plan[i] = new Play(a, b);
            gone[a] = gone[b] = true;
        }
        return plan;
    }

    private void Deal(IEnumerable<int> faces)
    {
        var pairs = faces.GroupBy(Family).SelectMany(group =>
        {
            int[] sorted = group.ToArray();
            random.Shuffle(sorted);
            return sorted.Chunk(2);
        }).ToArray();
        random.Shuffle(pairs);
        for (int i = 0; i < pairs.Length; i++)
        {
            var (a, b, _) = route[^(i + 1)];
            tiles[a] = tiles[a] with { Face = pairs[i][0] };
            tiles[b] = tiles[b] with { Face = pairs[i][1] };
        }
    }

    public bool TryPlay(Play action)
    {
        if (IsWon) return false;
        if (action == Shuffle)
        {
            var faces = tiles.Where(t => !removed[t.Id]).Select(t => t.Face).ToArray();
            var plan = PlanPairs();
            if (plan == null)
            {
                // A vertical stack alone cannot be paired. Repack the remaining tiles
                // into a solvable suffix of the original layout without changing faces.
                plan = firstRoute[^(Remaining / 2)..];
                Array.Fill(removed, true);
                foreach (var pair in plan) removed[pair.From] = removed[pair.To] = false;
            }
            route = plan;
            Deal(faces);
            Shuffles++;
            return true;
        }
        if (action.Index != -1 || !CanPair(action.From, action.To)) return false;
        removed[action.From] = removed[action.To] = true;
        Remaining -= 2;
        return true;
    }

    public Play? Hint()
    {
        if (IsWon) return null;
        foreach (var pair in route)
            if (CanPair(pair.From, pair.To)) return pair;
        // The player may have paired matching faces from two different planned pairs.
        Span<int> first = stackalloc int[36];
        first.Fill(-1);
        foreach (var tile in tiles)
        {
            if (!IsFree(tile.Id)) continue;
            int family = Family(tile.Face);
            if (first[family] != -1) return new Play(first[family], tile.Id);
            first[family] = tile.Id;
        }
        return Shuffle;
    }
}
