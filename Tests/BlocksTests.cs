using SolitaireCollection.Core;

internal static class BlocksTests
{
    public static void Run()
    {
        var blocked = new Blocks(12, 1);
        if (blocked.TryPlay(new(0, 8)) || blocked.TryPlay(new(-1)) ||
            !blocked.TryPlay(new(0, 9)) || blocked.Slot(0) != null ||
            !blocked.TryPlay(new(1, 12)) || !blocked.TryPlay(new(2, 16)) ||
            blocked.Lines != 1 || blocked.Grid[20] != -1 || blocked.Grid[24] != -1 ||
            blocked.Slot(0) == null)
            throw new Exception("Blocks should prevent wrapping, refill an empty rack and damage both blockers.");

        var game = new Blocks(7);
        Play[] steps = [new(0, 0), new(1, 18), new(2, 0), new(0, 2), new(2, 20), new(1, 13),
            new(1, 4), new(0, 29), new(2, 27), new(1, 6), new(2, 14), new(0, 7)];
        foreach (var step in steps)
            if (!game.TryPlay(step)) throw new Exception("Blocks replay diverged.");
        if (game.Streak != 2 || !game.CanGravity || !game.TryPlay(new(1, 5)) ||
            !game.TryPlay(new(-1)) || game.Lines != 3 || game.Power != 1 ||
            game.Hint() is not Play hint || !game.CanPlay(hint))
            throw new Exception("Gravity should spend a full charge and earn a gem from the new line.");

        var classic = new Blocks(7, Blocks.Classic);
        bool usedGravity = false;
        for (int i = 0; i < 50 && classic.Hint() is Play move; i++)
        {
            if (classic.CanGravity && !usedGravity) { move = new(-1); usedGravity = true; }
            var next = classic.Next;
            if (next == null || !classic.TryPlay(move) || (move.From >= 0 && classic.Slot(move.From) != next))
                throw new Exception("Classic should immediately refill the played slot from the preview.");
        }
        if (classic.Grid.Count != 100 || !usedGravity || !classic.IsWon || classic.Collected < 10)
            throw new Exception("Classic should count all collected gems even after spending gravity.");
    }
}
