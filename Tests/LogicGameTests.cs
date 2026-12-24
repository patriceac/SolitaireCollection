using SolitaireCollection.Core;

internal static class LogicGameTests
{
    public static void Run()
    {
        for (int level = 0; level < 3; level++)
        {
            var puzzle = new Sudoku(42, level);
            int blank = Enumerable.Range(0, 81).First(i => puzzle.Puzzle[i] == 0 && puzzle.Candidates(i) != 511);
            int duplicate = Enumerable.Range(1, 9).First(n => (puzzle.Candidates(blank) & (1 << (n - 1))) == 0);
            int given = Enumerable.Range(0, 81).First(i => puzzle.Puzzle[i] != 0);
            if (puzzle.TryPlay(new Play(given, 0)) || !puzzle.TryPlay(new Play(blank, 2, 1)) ||
                puzzle.Notes[blank] != 2 || !puzzle.TryPlay(new Play(blank, duplicate)) ||
                !puzzle.HasConflict(blank) || puzzle.Notes[blank] != 0)
                throw new Exception("Sudoku givens, notes or duplicate check failed.");
            for (int i = 0; i < 81 && puzzle.Hint() is Play step; i++)
                if (!puzzle.TryPlay(step)) throw new Exception("Invalid Sudoku hint.");
            if (!puzzle.IsWon || Enumerable.Range(0, 81).Any(puzzle.HasConflict))
                throw new Exception("Sudoku hints did not produce a valid solution.");

            var board = new Mahjong(42, level);
            int[] Faces() => board.Tiles.Where(t => !board.IsRemoved(t.Id)).Select(t => t.Face).Order().ToArray();
            if (board.Tiles.Count != 144 || board.Tiles.Any(t => t.Z > 0 &&
                board.IsFree(board.Tiles.Single(b => b.Z == t.Z - 1 && b.X == t.X && b.Y == t.Y).Id)))
                throw new Exception("Mahjong must cover each tile below a stack.");
            for (int i = 0; i < 72; i++)
            {
                if (level == 1 && i == 30)
                {
                    int[] before = Faces();
                    if (!board.TryPlay(Mahjong.Shuffle) || !before.SequenceEqual(Faces()))
                        throw new Exception("Shuffle changed the remaining Mahjong faces.");
                }
                var open = board.Tiles.Where(t => board.IsFree(t.Id)).ToArray();
                if (board.Matches != open.Sum(a => open.Count(b => a.Id < b.Id && board.CanPair(a.Id, b.Id))))
                    throw new Exception("Mahjong must count each playable pair once.");
                if (board.Hint() is not Play pair || pair == Mahjong.Shuffle ||
                    !board.TryPlay(pair) || board.TryPlay(pair))
                    throw new Exception("Mahjong must have a playable route of distinct pairs.");
            }
            if (!board.IsWon || board.Matches != 0 || board.Hint() != null) throw new Exception("Mahjong completion failed.");
        }
    }
}
