using System.Numerics;

namespace SolitaireCollection.Core;

public sealed class Sudoku : IRound
{
    private const int AllDigits = 0x1ff;
    private static readonly int[][] Peers = Enumerable.Range(0, 81).Select(i =>
        Enumerable.Range(0, 81).Where(j => i != j &&
            (i / 9 == j / 9 || i % 9 == j % 9 || Box(i) == Box(j))).ToArray()).ToArray();

    private readonly int[] solution = new int[81], entries, notes = new int[81];
    public IReadOnlyList<int> Puzzle { get; }
    public IReadOnlyList<int> Entries { get; }
    public IReadOnlyList<int> Notes { get; }
    public int Score => 10 * Enumerable.Range(0, 81).Count(i => Puzzle[i] == 0 && entries[i] == solution[i]);
    public bool IsWon => entries.AsSpan().SequenceEqual(solution);
    public bool IsLost => false;

    public Sudoku(int seed, int option = 0)
    {
        int target = option switch { 0 => 42, 1 => 34, 2 => 27, _ => throw new ArgumentOutOfRangeException(nameof(option)) };
        var random = new Random(seed);
        var used = new int[27];
        Search(solution, used, random);
        var puzzle = (int[])solution.Clone();
        int[] order = Enumerable.Range(0, 81).ToArray();
        random.Shuffle(order);
        int clues = 81;
        foreach (int i in order)
        {
            Toggle(used, i, Bit(puzzle[i]));
            puzzle[i] = 0;
            if (Search(puzzle, used) == 1)
            {
                if (--clues == target) break;
                continue;
            }
            puzzle[i] = solution[i];
            Toggle(used, i, Bit(puzzle[i]));
        }
        entries = (int[])puzzle.Clone();
        Puzzle = Array.AsReadOnly(puzzle);
        Entries = Array.AsReadOnly(entries);
        Notes = Array.AsReadOnly(notes);
    }

    private static int Box(int i) => i / 27 * 3 + i % 9 / 3;
    private static int Bit(int digit) => digit == 0 ? 0 : 1 << (digit - 1);
    private static void Toggle(int[] used, int i, int bit)
    {
        used[i / 9] ^= bit;
        used[9 + i % 9] ^= bit;
        used[18 + Box(i)] ^= bit;
    }

    // Random mode keeps the first solution. Counting mode restores the board and stops at two.
    private static int Search(int[] board, int[] used, Random? random = null)
    {
        int cell = -1, fewest = 10, choices = 0;
        for (int i = 0; i < board.Length; i++)
        {
            if (board[i] != 0) continue;
            int mask = AllDigits & ~(used[i / 9] | used[9 + i % 9] | used[18 + Box(i)]);
            int count = BitOperations.PopCount((uint)mask);
            if (count == 0) return 0;
            if (count >= fewest) continue;
            (cell, fewest, choices) = (i, count, mask);
            if (count == 1) break;
        }
        if (cell == -1) return 1;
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
        foreach (int peer in Peers[cell]) mask &= ~Bit(entries[peer]);
        return mask;
    }

    public bool HasConflict(int cell) => (uint)cell < 81 && entries[cell] != 0 &&
        Peers[cell].Any(i => entries[i] == entries[cell]);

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
        foreach (int peer in Peers[cell]) notes[peer] &= ~Bit(digit);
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
