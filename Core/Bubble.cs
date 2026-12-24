namespace SolitaireCollection.Core;

public readonly record struct Point2(double X, double Y);
public sealed record Shot(int Cell, IReadOnlyList<Point2> Path);

// Coordinates are in bubble diameters. The player aims in tenths of a degree from vertical.
public sealed class Bubble : IRound
{
    public const int Width = 11, DangerRow = 14, MaxAngle = 760;
    public const int Shoot = 0, Swap = 1;
    public const int Classic = 3, BonusTarget = 50, BonusShots = 10;
    public const double RowHeight = 0.8660254037844386;
    public static readonly Point2 Launcher = new(Width / 2.0, 14.5);
    private readonly int[] cells = new int[Width * (DangerRow + 1)];
    private readonly int[] queue = new int[5];
    private readonly Random random;
    private readonly int colors;
    private int parity;
    public IReadOnlyList<int> Cells { get; }
    public IReadOnlyList<int> Queue { get; }
    public int Score { get; private set; }
    public int MissesLeft { get; private set; }
    public int MissLimit { get; }
    public bool IsClassic { get; }
    public int ShotsLeft { get; private set; }
    public int Matched { get; private set; }
    public bool IsWon => !cells.Any(c => c != 0);
    public bool IsLost => cells.AsSpan(DangerRow * Width).ContainsAnyExcept(0) ||
        IsClassic && ShotsLeft == 0 && !IsWon;

    public Bubble(int seed, int option = 0)
    {
        random = new(seed);
        IsClassic = option == Classic;
        colors = IsClassic ? 3 : 4 + option;
        ShotsLeft = IsClassic ? 60 : 0;
        MissesLeft = MissLimit = IsClassic ? 0 : 6 - option;
        Cells = Array.AsReadOnly(cells);
        Queue = Array.AsReadOnly(queue);
        for (int row = 0; row < (IsClassic ? 7 : 5 + option); row++) FillRow(row, colors);
        for (int i = 0; i < queue.Length; i++) queue[i] = PickColor();
    }

    private bool Short(int row) => (row + parity) % 2 == 1;
    private bool Valid(int r, int c) => r >= 0 && r <= DangerRow &&
        c >= 0 && c < Width - (Short(r) ? 1 : 0);

    public Point2 Center(int id) => new(id % Width + (Short(id / Width) ? 1 : .5),
        .5 + id / Width * RowHeight);

    private IEnumerable<int> Neighbors(int id)
    {
        int r = id / Width, c = id % Width, left = c - (Short(r) ? 0 : 1);
        if (Valid(r, c - 1)) yield return id - 1;
        if (Valid(r, c + 1)) yield return id + 1;
        foreach (int row in new[] { r - 1, r + 1 })
        {
            if (Valid(row, left)) yield return row * Width + left;
            if (Valid(row, left + 1)) yield return row * Width + left + 1;
        }
    }

    private int PickColor()
    {
        var choices = cells.Where(n => n > 0).Distinct().ToArray();
        return choices.Length == 0 ? 0 : choices[random.Next(choices.Length)];
    }

    private void FillRow(int r, int count)
    {
        for (int c = 0; Valid(r, c); c++)
            cells[r * Width + c] = c > 0 && random.Next(4) == 0 ? cells[r * Width + c - 1]
                : random.Next(1, count + 1);
    }

    private static double DistanceSq(Point2 a, Point2 b) =>
        (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);

    // Intersect the ray with the ceiling, the next side wall and all occupied cells.
    // The preview and the actual shot share the same collision calculation.
    public Shot? Trace(int angle)
    {
        if (angle < -MaxAngle || angle > MaxAngle || IsLost || IsWon) return null;
        double radians = Math.PI * angle / 1800, dx = Math.Sin(radians), dy = -Math.Cos(radians);
        var p = Launcher;
        List<Point2> path = [p];
        for (int bounce = 0; bounce < 9; bounce++)
        {
            double ceiling = (.5 - p.Y) / dy;
            double wall = dx == 0 ? double.PositiveInfinity : ((dx < 0 ? .5 : Width - .5) - p.X) / dx;
            double t = Math.Min(ceiling, wall);
            int hit = -1;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == 0) continue;
                var b = Center(i);
                double along = (b.X - p.X) * dx + (b.Y - p.Y) * dy;
                if (along <= 0) continue;
                double discriminant = along * along - DistanceSq(b, p) + 1;
                if (discriminant <= 0) continue;
                double contact = along - Math.Sqrt(discriminant);
                if (contact >= -1e-8 && contact < t) (t, hit) = (contact, i);
            }
            p = new(p.X + dx * t, p.Y + dy * t);
            path.Add(p);
            if (hit == -1 && wall < ceiling) { dx = -dx; continue; }
            var adjacent = hit >= 0 ? Neighbors(hit) :
                Enumerable.Range(0, Width).Where(c => Valid(0, c));
            int target = adjacent.Where(i => cells[i] == 0)
                .OrderBy(i => DistanceSq(Center(i), p)).FirstOrDefault(-1);
            if (target < 0) return null;
            path.Add(Center(target));
            return new Shot(target, path);
        }
        return null;
    }

    private HashSet<int> Flood(IEnumerable<int> start, int color = 0)
    {
        var found = new HashSet<int>(start);
        Queue<int> queue = new(found);
        while (queue.TryDequeue(out int id))
            foreach (int i in Neighbors(id))
                if (cells[i] != 0 && (color == 0 || cells[i] == color) && found.Add(i))
                    queue.Enqueue(i);
        return found;
    }

    public bool TryPlay(Play action)
    {
        if (action.Index != -1 || IsWon || IsLost) return false;
        if (action.From == Swap && action.To is >= 1 and < 5 && queue[0] != queue[action.To])
        {
            (queue[0], queue[action.To]) = (queue[action.To], queue[0]);
            return true;
        }
        if (action.From != Shoot || Trace(action.To) is not Shot shot) return false;
        if (IsClassic) ShotsLeft--;
        cells[shot.Cell] = queue[0];
        var group = Flood([shot.Cell], queue[0]);
        if (group.Count >= 3)
        {
            foreach (int i in group) cells[i] = 0;
            var attached = Flood(Enumerable.Range(0, Width).Where(i => cells[i] > 0));
            Score += group.Count * 10;
            if (IsClassic)
            {
                int previous = Matched / BonusTarget;
                Matched += group.Count;
                ShotsLeft += (Matched / BonusTarget - previous) * BonusShots;
            }
            for (int i = Width; i < cells.Length; i++)
                if (cells[i] > 0 && !attached.Contains(i)) { cells[i] = 0; Score += IsClassic ? 10 : 20; }
        }
        else if (!IsClassic && --MissesLeft == 0 && !IsLost)
        {
            Array.Copy(cells, 0, cells, Width, cells.Length - Width);
            Array.Clear(cells, 0, Width);
            parity ^= 1;
            FillRow(0, colors);
            MissesLeft = MissLimit;
        }
        Array.Copy(queue, 1, queue, 0, queue.Length - 1);
        queue[^1] = PickColor();
        for (int i = 0; i < queue.Length; i++)
            if (!cells.Contains(queue[i])) queue[i] = PickColor();
        return true;
    }

    public Play? Hint()
    {
        if (IsWon || IsLost) return null;
        var seen = new HashSet<int>();
        int best = int.MinValue;
        Play? hint = null;
        for (int a = -MaxAngle; a <= MaxAngle; a += 10)
        {
            if (Trace(a) is not Shot shot || !seen.Add(shot.Cell)) continue;
            int matches = Flood([shot.Cell], queue[0]).Count;
            int quality = matches * 100 - shot.Cell / Width - shot.Path.Count;
            if (quality > best) (best, hint) = (quality, new Play(Shoot, a));
        }
        return hint;
    }
}
