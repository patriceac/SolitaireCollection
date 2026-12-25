using System.Numerics;

namespace SolitaireCollection.Core;

public sealed class Sudoku : IRound
{
    private const int AllDigits = 0x1ff;
    public const int Irregular = 3, Expert = 4, Master = 5, Grandmaster = 6;
    private int branches;
    private readonly int[] regions;
    private readonly int[][] peers;
    private readonly int[] solution = new int[81], entries, notes = new int[81];
    public IReadOnlyList<int> Puzzle { get; }
    public IReadOnlyList<int> Entries { get; }
    public IReadOnlyList<int> Notes { get; }
    public int Score => 10 * Enumerable.Range(0, 81).Count(i => Puzzle[i] == 0 && entries[i] == solution[i]);
    public bool IsWon => entries.AsSpan().SequenceEqual(solution);
    public bool IsLost => false;

    public Sudoku(int seed, int option = 0)
    {
        int target = option switch
        {
            0 => 42, 1 or Irregular => 34, 2 => 27, Expert => 26, Master => 25, Grandmaster => 24,
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
        var random = new Random(option < Expert ? seed : seed ^ (option * 7919));
        var used = new int[27];
        var cells = Enumerable.Range(0, 81).ToArray();
        const string shape = "000111222" + "000141222" + "030144552" +
                             "330144522" + "333114555" + "363444855" +
                             "366777885" + "667777888" + "666677888";
        regions = cells.Select(i => option == Irregular ? shape[i] - '0' : i / 27 * 3 + i % 9 / 3).ToArray();
        Search(solution, used, random);
        if (option == Irregular)
        {
            // Solve in a consistent search order, then rotate or reflect the whole filled grid.
            int symmetry = random.Next(8);
            int Source(int i)
            {
                int x = i % 9, y = i / 9;
                if ((symmetry & 1) != 0) (x, y) = (y, x);
                return ((symmetry & 2) != 0 ? 8 - y : y) * 9 + ((symmetry & 4) != 0 ? 8 - x : x);
            }
            regions = cells.Select(i => regions[Source(i)]).ToArray();
            solution = cells.Select(i => solution[Source(i)]).ToArray();
        }
        peers = cells.Select(i => cells.Where(j => i != j &&
            (i / 9 == j / 9 || i % 9 == j % 9 || Region(i) == Region(j))).ToArray()).ToArray();
        // For advanced levels also rate the work to prove uniqueness. Count
        // branching choices, not forced placements, and bound generation for undo.
        int difficulty = option switch { Expert => 40, Master => 125, Grandmaster => 350, _ => 0 };
        int[] puzzle = [];
        int best = int.MaxValue;
        for (int attempt = 0; attempt < 32; attempt++)
        {
            var grid = (int[])solution.Clone();
            var masks = (int[])used.Clone();
            random.Shuffle(cells);
            int clues = 81, effort = 0;
            foreach (int i in cells)
            {
                Toggle(masks, i, Bit(grid[i]));
                grid[i] = 0;
                branches = 0;
                if (Search(grid, masks) == 1)
                {
                    effort = branches;
                    if (--clues == target) break;
                    continue;
                }
                grid[i] = solution[i];
                Toggle(masks, i, Bit(grid[i]));
            }
            if (difficulty == 0) { puzzle = grid; break; }
            int distance = Math.Abs(effort - difficulty) + (clues - target) * difficulty / 3;
            if (distance < best) (best, puzzle) = (distance, grid);
            if (best <= difficulty / 3) break;
        }
        entries = (int[])puzzle.Clone();
        Puzzle = Array.AsReadOnly(puzzle);
        Entries = Array.AsReadOnly(entries);
        Notes = Array.AsReadOnly(notes);
    }

    public int Region(int i) => regions[i];
    private static int Bit(int digit) => digit == 0 ? 0 : 1 << (digit - 1);
    private void Toggle(int[] used, int i, int bit)
    {
        used[i / 9] ^= bit;
        used[9 + i % 9] ^= bit;
        used[18 + Region(i)] ^= bit;
    }

    // Random mode keeps the first solution. Counting mode restores the board and stops at two.
    private int Search(int[] board, int[] used, Random? random = null)
    {
        int cell = -1, fewest = 10, choices = 0;
        for (int i = 0; i < board.Length; i++)
        {
            if (board[i] != 0) continue;
            int mask = AllDigits & ~(used[i / 9] | used[9 + i % 9] | used[18 + Region(i)]);
            int count = BitOperations.PopCount((uint)mask);
            if (count == 0) return 0;
            if (count >= fewest) continue;
            (cell, fewest, choices) = (i, count, mask);
            if (count == 1) break;
        }
        if (cell == -1) return 1;
        if (fewest > 1) branches++;
        int found = 0;
        while (choices != 0 && found < 2)
        {
            int pick = choices;
            if (random != null)
                for (int n = random.Next(BitOperations.PopCount((uint)choices)); n > 0; n--) pick &= pick - 1;
            int bit = pick & -pick;
            choices ^= bit;
            board[cell] = BitOperations.TrailingZeroCount((uint)bit) + 1;
            Toggle(used, cell, bit);
            found += Search(board, used, random);
            if (random != null && found != 0) return 1;
            Toggle(used, cell, bit);
            board[cell] = 0;
        }
        return found;
    }

    // Both notes and candidates use bit 0 for 1, bit 1 for 2, and so on.
    public int Candidates(int cell)
    {
        if ((uint)cell >= 81 || entries[cell] != 0) return 0;
        int mask = AllDigits;
        foreach (int peer in peers[cell]) mask &= ~Bit(entries[peer]);
        return mask;
    }

    public bool HasConflict(int cell) => (uint)cell < 81 && entries[cell] != 0 &&
        peers[cell].Any(i => entries[i] == entries[cell]);

    public bool TryPlay(Play action)
    {
        var (cell, digit, mode) = action;
        if ((uint)cell >= 81 || (uint)digit > 9 || mode is < -1 or > 1 || Puzzle[cell] != 0 || IsWon) return false;
        if (mode == 1)
        {
            if (entries[cell] != 0 || digit == 0) return false;
            notes[cell] ^= Bit(digit);
            return true;
        }
        if (entries[cell] == digit && notes[cell] == 0) return false;
        entries[cell] = digit;
        notes[cell] = 0;
        foreach (int peer in peers[cell]) notes[peer] &= ~Bit(digit);
        return true;
    }

    public Play? Hint()
    {
        int best = -1, fewest = 10;
        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i] == solution[i]) continue;
            if (entries[i] != 0) return new Play(i, solution[i]);
            int count = BitOperations.PopCount((uint)Candidates(i));
            if (count < fewest) (best, fewest) = (i, count);
        }
        return best == -1 ? null : new Play(best, solution[best]);
    }
}
