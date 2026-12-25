namespace SolitaireCollection.Core;

public sealed class Minesweeper : IRound
{
    public const int Flag = 1, Classic = 3;
    public int Width { get; }
    public int Height { get; }
    public int MineCount { get; }
    public int Flags { get; private set; }
    public int Exploded { get; private set; } = -1;
    public int Opened { get; private set; }
    public int Score => Opened * 10;
    public bool IsLost => Exploded >= 0;
    public bool IsWon => !IsLost && Opened == open.Length - MineCount;
    private readonly int seed;
    private readonly bool[] open, flags, mines;
    private readonly int[] counts;

    public Minesweeper(int seed, int option = 0)
    {
        this.seed = seed;
        (Width, Height, MineCount) = option switch
        {
            0 => (9, 9, 10), 1 => (16, 16, 40), 2 => (30, 16, 99), Classic => (8, 8, 9),
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
        open = new bool[Width * Height];
        flags = new bool[open.Length];
        mines = new bool[open.Length];
        counts = new int[open.Length];
    }

    public bool IsOpen(int cell) => open[cell];
    public bool IsFlagged(int cell) => flags[cell];
    public bool IsMine(int cell) => mines[cell];
    public int Adjacent(int cell) => counts[cell];

    // The preview and the click must agree, even if a flag is on the wrong square.
    public int[] ChordTargets(int cell)
    {
        if ((uint)cell >= open.Length || !open[cell] || IsLost || IsWon ||
            Around(cell).Count(i => flags[i]) != counts[cell]) return [];
        return Around(cell).Where(i => !open[i] && !flags[i]).ToArray();
    }

    private IEnumerable<int> Around(int cell)
    {
        int x = cell % Width, y = cell / Width;
        for (int row = Math.Max(0, y - 1); row <= Math.Min(y + 1, Height - 1); row++)
            for (int col = Math.Max(0, x - 1); col <= Math.Min(x + 1, Width - 1); col++)
                if (row != y || col != x) yield return row * Width + col;
    }

    // Place mines only after the first reveal so the opening and all its neighbors are safe.
    private void Plant(int first)
    {
        var choices = Enumerable.Range(0, open.Length).Except(Around(first).Append(first)).ToArray();
        new Random(seed).Shuffle(choices);
        foreach (int cell in choices.Take(MineCount))
        {
            mines[cell] = true;
            foreach (int other in Around(cell)) counts[other]++;
        }
    }

    public bool TryPlay(Play action)
    {
        int cell = action.From;
        if ((uint)cell >= open.Length || IsLost || IsWon || action.Index != -1) return false;
        if (action.To == Flag)
        {
            if (open[cell] || !flags[cell] && Flags == MineCount) return false;
            flags[cell] = !flags[cell];
            Flags += flags[cell] ? 1 : -1;
            return true;
        }
        if (action.To != -1 || flags[cell]) return false;
        if (Opened == 0) Plant(cell);
        if (!open[cell]) return Reveal(cell);
        // Opening a numbered square again clears its neighbors if the flag count agrees.
        bool changed = false;
        foreach (int other in ChordTargets(cell))
        {
            changed |= Reveal(other);
            if (IsLost) break;
        }
        return changed;
    }

    private bool Reveal(int cell)
    {
        if (flags[cell] || open[cell]) return false;
        if (mines[cell]) { Exploded = cell; return true; }
        open[cell] = true;
        Opened++;
        if (counts[cell] == 0)
            foreach (int other in Around(cell)) Reveal(other);
        return true;
    }

    public Play? Hint()
    {
        if (IsWon || IsLost) return null;
        int center = Height / 2 * Width + Width / 2;
        if (Opened == 0 && !flags[center]) return new(center);
        for (int i = 0; i < open.Length; i++)
            if (!open[i] && !mines[i] && !flags[i] && (Opened == 0 || Around(i).Any(n => open[n])))
                return new(i);
        for (int i = 0; i < open.Length; i++)
            if (!open[i] && !mines[i]) return flags[i] ? new(i, Flag) : new(i);
        return null;
    }
}
