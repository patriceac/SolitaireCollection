using SolitaireCollection.Core;

internal static class PuzzleChecks
{
    public static void Run()
    {
        foreach (int level in new[] { Sudoku.Expert, Sudoku.Master, Sudoku.Grandmaster })
        {
            var puzzle = new Sudoku(0, level);
            if (puzzle.Puzzle.Count(v => v != 0) != 30 - level ||
                !puzzle.Puzzle.SequenceEqual(new Sudoku(0, level).Puzzle))
                throw new Exception("Advanced Sudoku should reproduce the same starting clues.");
            while (puzzle.Hint() is Play step)
                if (!puzzle.TryPlay(step)) throw new Exception("Advanced Sudoku hint failed.");
            if (!puzzle.IsWon) throw new Exception("Advanced Sudoku did not finish.");
        }

        var turtle = new Mahjong(57, Mahjong.Turtle);
        if (!turtle.Tiles.GroupBy(t => t.Z).Select(g => g.Count()).SequenceEqual([87, 36, 16, 4, 1]) ||
            turtle.Tiles.Any(t => (t.Z == 3 || t.Z == 0 && t.Y is 3 or 4) && turtle.IsFree(t.Id)))
            throw new Exception("Turtle's cap and wings must block all overlapping tiles.");
        for (int i = 0; i < 72; i++)
        {
            if (turtle.Hint() is not Play pair || pair == Mahjong.Shuffle || !turtle.TryPlay(pair))
                throw new Exception("Turtle needs a complete route without reshuffling.");
            if (i == 0 && turtle.Tiles.Any(t => t.Z == 3 && !turtle.IsFree(t.Id)))
                throw new Exception("Removing the cap should expose all four tiles.");
        }

        if (!WordGames.Swipe(12, 3).SequenceEqual([9, 6, 3]) ||
            !WordGames.Swipe(3, 0).SequenceEqual([2, 1, 0]) || WordGames.Swipe(3, 4).Any())
            throw new Exception("Fast swipes should include intermediate tiles without wrapping rows.");

        var mines = new Minesweeper(57);
        mines.TryPlay(new(0));
        var cells = Enumerable.Range(0, mines.Width * mines.Height);
        foreach (int i in cells.Where(mines.IsMine)) mines.TryPlay(new(i, Minesweeper.Flag));
        int source = cells.First(i => mines.ChordTargets(i).Length > 0);
        int[] preview = mines.ChordTargets(source);
        if (preview.Any(i => mines.IsOpen(i) || mines.IsFlagged(i)) ||
            !mines.TryPlay(new(source)) || !preview.All(mines.IsOpen) || mines.ChordTargets(source).Length > 0)
            throw new Exception("The numbered square must uncover all previewed tiles.");
    }
}
