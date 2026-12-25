namespace SolitaireCollection.Core;

public sealed class Jewel : IRound
{
    public const int Size = 8, Bank = Size * Size, Classic = 3, PerColor = 8, Capacity = 9;
    public sealed record Wave(ulong Removed, IReadOnlyList<int> Grid, IReadOnlyList<byte> Fall);
    public static IReadOnlyList<int> Targets { get; } = Array.AsReadOnly(new[] { 1, 2, 4 });
    private readonly Random rng;
    private readonly int[] grid = new int[Bank];
    private readonly int[] bank;
    private readonly int[] collected = new int[6];
    private readonly List<Wave> waves = [];
    public bool IsClassic { get; }
    public IReadOnlyList<Wave> Waves { get; }
    public int Collected(int color) => collected[color];
    public IReadOnlyList<int> Grid { get; }
    public IReadOnlyList<int> Bonuses { get; }
    public int Goal { get; }
    public int Cleared { get; private set; }
    public int Score { get; private set; }
    public bool IsWon => IsClassic ? Targets.All(c => collected[c] >= PerColor) : Cleared >= Goal;
    public bool IsLost => !IsWon && !Moves().Any();

    public Jewel(int seed, int option = 0)
    {
        if (option is < 0 or > Classic) throw new ArgumentOutOfRangeException(nameof(option));
        IsClassic = option == Classic;
        bank = new int[IsClassic ? 5 : 4 + option];
        Grid = Array.AsReadOnly(grid);
        Bonuses = Array.AsReadOnly(bank);
        Waves = waves.AsReadOnly();
        Goal = IsClassic ? Targets.Count * PerColor : 24 + option * 5;
        rng = new Random(seed);
        Deal();
    }

    private void Deal()
    {
        // Avoid matches on the initial board and deals with too few opening moves.
        do
        {
            for (int i = 0; i < Bank; i++)
            {
                int n;
                do n = rng.Next(1, bank.Length + 1);
                while ((i % Size >= 2 && grid[i - 1] == n && grid[i - 2] == n) ||
                    (i >= 2 * Size && grid[i - Size] == n && grid[i - 2 * Size] == n));
                grid[i] = n;
            }
        } while (Moves().TakeWhile(m => m.Action.From < Bank).Take(6).Count() < 6);
    }

    // Bank + color - 1 identifies a gem in the player's reserve.
    private ulong Match(Play play)
    {
        var (from, to, index) = play;
        if (index != -1 || from < 0 || from >= Bank + bank.Length || to < 0 || to >= Bank)
            return 0;
        bool bonus = from >= Bank;
        if (bonus)
        {
            if (bank[from - Bank] == 0) return 0;
        }
        else if (grid[from] == 0 || Math.Abs(from / Size - to / Size) + Math.Abs(from % Size - to % Size) != 1)
            return 0;

        int source = bonus ? from - Bank + 1 : grid[from], dest = grid[to];
        if (source == dest) return 0;
        int At(int i) => i == to ? source : i == from ? dest : grid[i];
        ulong Line(int id, int step, int position)
        {
            int kind = At(id);
            if (kind == 0) return 0;
            ulong mask = 1UL << id;
            for (int k = 1; k <= position && At(id - k * step) == kind; k++) mask |= 1UL << (id - k * step);
            for (int k = 1; k < Size - position && At(id + k * step) == kind; k++) mask |= 1UL << (id + k * step);
            return System.Numerics.BitOperations.PopCount(mask) >= 3 ? mask : 0;
        }
        ulong Lines(int i) => Line(i, 1, i % Size) | Line(i, Size, i / Size);
        return Lines(to) | (bonus ? 0 : Lines(from));
    }

    public ulong Preview(Play action) => IsWon ? 0 : Match(action);
    public bool CanPlay(Play action) => Preview(action) != 0;

    private IEnumerable<(Play Action, int Priority)> Moves()
    {
        for (int i = 0; i < Bank + bank.Length; i++)
        {
            if (i < Bank ? grid[i] == 0 : bank[i - Bank] == 0) continue;
            int start = i < Bank ? Math.Max(0, i - Size) : 0;
            int end = i < Bank ? Math.Min(Bank, i + Size + 1) : Bank;
            for (int j = start; j < end; j++)
            {
                if (i < Bank && j < i && grid[j] > 0) continue;
                var action = new Play(i, j);
                ulong matched = Match(action);
                if (matched == 0) continue;
                // Value only the gems still needed, including both sides of a double match.
                int priority = System.Numerics.BitOperations.PopCount(matched);
                if (IsClassic)
                {
                    int source = i < Bank ? grid[i] : i - Bank + 1;
                    int sourceCount = 0;
                    for (ulong bits = matched; bits != 0; bits &= bits - 1)
                    {
                        int id = System.Numerics.BitOperations.TrailingZeroCount(bits);
                        if (id == j || id != i && grid[id] == source) sourceCount++;
                    }
                    int Progress(int color, int count) => Targets.Contains(color)
                        ? Math.Clamp(PerColor - collected[color], 0, count) : 0;
                    priority += Bank * (Progress(source, sourceCount) + Progress(grid[j], priority - sourceCount));
                }
                yield return (action, priority);
            }
        }
    }

    public Play? Hint() => IsWon ? null : Moves().OrderByDescending(m => m.Priority)
        .ThenBy(m => m.Action.From >= Bank).Select(m => (Play?)m.Action).FirstOrDefault();

    public bool TryPlay(Play action)
    {
        if (IsWon) return false;
        ulong match = Match(action);
        if (match == 0) return false;
        var (from, to, _) = action;
        if (from >= Bank)
        {
            bank[from - Bank]--;
            grid[to] = from - Bank + 1;
        }
        else (grid[from], grid[to]) = (grid[to], grid[from]);
        if (IsClassic) { Cascade(); return true; }

        // The three original puzzle modes leave gaps for the next move.
        int count = System.Numerics.BitOperations.PopCount(match);
        if (from < Bank || count >= 4)
        {
            int gem = (match & (1UL << to)) != 0 ? grid[to] : grid[from];
            bank[gem - 1]++;
        }
        for (int i = 0; i < Bank; i++)
            if ((match & (1UL << i)) != 0) grid[i] = 0;
        Cleared += count;
        Score += count * 10 * (count - 2);
        return true;
    }

    private void Cascade()
    {
        waves.Clear();
        while (true)
        {
            ulong matched = 0;
            void Run(int start, int step, int position)
            {
                int color = grid[start];
                if (position > 0 && grid[start - step] == color) return;
                int n = 1;
                while (position + n < Size && grid[start + n * step] == color) n++;
                if (n < 3) return;
                for (int k = 0; k < n; k++) matched |= 1UL << (start + k * step);
                Score += 10 * (n - 2);
                if (n >= 4 && bank.Sum() < Capacity) bank[color - 1]++;
            }
            for (int i = 0; i < Bank; i++)
            {
                Run(i, 1, i % Size);
                Run(i, Size, i / Size);
            }
            if (matched == 0) break;

            // Count intersections once, then compact each column from its bottom edge.
            var fall = new byte[Bank];
            for (int col = 0; col < Size; col++)
            {
                int to = Bank - Size + col;
                byte gap = 0;
                for (int i = to; i >= 0; i -= Size)
                {
                    if ((matched & (1UL << i)) != 0)
                    {
                        collected[grid[i]]++;
                        Cleared++;
                        gap++;
                        continue;
                    }
                    grid[to] = grid[i];
                    fall[to] = gap;
                    to -= Size;
                }
                for (; to >= 0; to -= Size)
                {
                    grid[to] = rng.Next(1, bank.Length + 1);
                    fall[to] = gap;
                }
            }
            waves.Add(new(matched, Array.AsReadOnly(grid.ToArray()), Array.AsReadOnly(fall)));
            if (waves.Count == 16) break;
        }
        // Bound exceptional chains and replace stalled layouts without consuming a player move.
        if (waves.Count == 16 || !IsWon && !Moves().Any(m => m.Action.From < Bank))
        {
            Deal();
            waves[^1] = waves[^1] with { Grid = Array.AsReadOnly(grid.ToArray()) };
        }
    }
}
