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

        var classic = new Minesweeper(57, Minesweeper.Classic);
        if (classic.Width != 8 || classic.Height != 8 || !classic.TryPlay(new(36)) ||
            classic.Adjacent(36) != 0 || Enumerable.Range(0, 64).Count(classic.IsMine) != 9)
            throw new Exception("Classic should open a safe area on an 8 × 8 board with nine mines.");
        foreach (int i in Enumerable.Range(0, 64).Where(i => !classic.IsMine(i))) classic.TryPlay(new(i));
        if (!classic.IsWon || classic.Opened != 55 || classic.Flags != 0)
            throw new Exception("Revealing all safe Classic cells should win without requiring flags.");
    }
}
