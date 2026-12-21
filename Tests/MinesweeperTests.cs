using SolitaireCollection.Core;

internal static class MinesweeperTests
{
    public static void Run()
    {
        var game = new Minesweeper(57);
        if (!game.TryPlay(new(0, Minesweeper.Flag)) || game.TryPlay(new(0)) ||
            !game.TryPlay(new(0, Minesweeper.Flag)) || !game.TryPlay(new(0)) ||
            game.Adjacent(0) != 0 || game.Opened < 4)
            throw new Exception("Flags must protect cells and the opening must be clear.");
        var cells = Enumerable.Range(0, game.Width * game.Height);
        if (cells.Count(game.IsMine) != game.MineCount) throw new Exception("Incorrect mine count.");
        int mine = cells.First(game.IsMine);
        if (!game.TryPlay(new(mine)) || !game.IsLost || game.IsWon || game.Hint() != null)
            throw new Exception("Revealing a mine must end the round.");
        var chord = new Minesweeper(57);
        chord.TryPlay(new(0));
        foreach (int cell in cells.Where(chord.IsMine)) chord.TryPlay(new(cell, Minesweeper.Flag));
        if (!cells.Any(c => chord.IsOpen(c) && chord.TryPlay(new(c))) || chord.IsLost)
            throw new Exception("Clicking a correctly flagged number should uncover adjacent safe cells.");
    }
}
