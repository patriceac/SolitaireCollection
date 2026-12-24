using SolitaireCollection.Core;

internal static class SudokuTests
{
    public static void Run()
    {
        var puzzle = new Sudoku(1, Sudoku.Irregular);
        var cells = Enumerable.Range(0, 81).ToArray();
        foreach (var region in cells.GroupBy(puzzle.Region))
        {
            var connected = new HashSet<int>();
            void Visit(int cell)
            {
                if (!connected.Add(cell)) return;
                foreach (int n in region)
                    if (Math.Abs(cell / 9 - n / 9) + Math.Abs(cell % 9 - n % 9) == 1) Visit(n);
            }
            Visit(region.First());
            if (region.Count() != 9 || connected.Count != 9)
                throw new Exception("Irregular Sudoku needs connected nine-cell regions.");
        }

        // Cell 0 shares a region with 28, while 11 is in a different region in the same 3x3 box.
        if (!puzzle.TryPlay(new(11, 8, 1)) || !puzzle.TryPlay(new(28, 8, 1)) || !puzzle.TryPlay(new(0, 8)) ||
            puzzle.Notes[11] != 128 || puzzle.Notes[28] != 0 || (puzzle.Candidates(28) & 128) != 0 ||
            puzzle.HasConflict(0) || !puzzle.TryPlay(new(28, 8)) || !puzzle.HasConflict(0))
            throw new Exception("Notes, candidates and conflicts must use the outlined regions.");
        for (int i = 0; i < 81 && puzzle.Hint() is Play step; i++)
            if (!puzzle.TryPlay(step)) throw new Exception("Invalid irregular hint.");
        if (!puzzle.IsWon || cells.Any(puzzle.HasConflict))
            throw new Exception("Irregular hints must finish with a valid grid.");
    }
}
