namespace SolitaireCollection.Core;

// The board stays still after a match. A collected gem can replace a tile or fill a gap.
public sealed class Jewel : IRound
{
    public const int Size = 8, Bank = Size * Size;
    private readonly int[] grid = new int[Bank];
    private readonly int[] bank;
    public IReadOnlyList<int> Grid { get; }
    public IReadOnlyList<int> Bonuses { get; }
    public int Goal { get; }
    public int Cleared { get; private set; }
    public int Score { get; private set; }
    public bool IsWon => Cleared >= Goal;
    public bool IsLost => !IsWon && !Moves().Any();

    public Jewel(int seed, int option = 0)
    {
        if (option is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(option));
        bank = new int[4 + option];
        Grid = Array.AsReadOnly(grid);
        Bonuses = Array.AsReadOnly(bank);
        Goal = 24 + option * 5;
        var rng = new Random(seed);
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
        } while (Moves().Take(6).Count() < 6);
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

    public bool CanPlay(Play action) => !IsWon && Match(action) != 0;

    private IEnumerable<(Play Action, int Count)> Moves()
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
                if (matched != 0) yield return (action, System.Numerics.BitOperations.PopCount(matched));
            }
        }
    }

    public Play? Hint() => IsWon ? null : Moves().OrderByDescending(m => m.Count)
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
}
