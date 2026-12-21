using SolitaireCollection.Core;

internal static class JigsawTests
{
    public static void Run()
    {
        for (int option = 0; option < 3; option++)
        {
            var puzzle = new Jigsaw(42, option);
            if (!puzzle.Pieces.SequenceEqual(new Jigsaw(42, option).Pieces))
                throw new Exception("Jigsaw deal is not repeatable.");
            foreach (var p in puzzle.Pieces)
            {
                if (p.Left != (p.Id % puzzle.Columns == 0 ? 0 : -puzzle.Pieces[p.Id - 1].Right) ||
                    p.Top != (p.Id < puzzle.Columns ? 0 : -puzzle.Pieces[p.Id - puzzle.Columns].Bottom) ||
                    (p.Right == 0) != (p.Id % puzzle.Columns == puzzle.Columns - 1) ||
                    (p.Bottom == 0) != (p.Id >= puzzle.Pieces.Count - puzzle.Columns))
                    throw new Exception("Mismatched jigsaw edges.");
            }
        }

        var game = new Jigsaw(7);
        if (!game.TryPlay(new(0, 600, 500)) || !game.TryPlay(new(1, 1550, 550)) ||
            game.Pieces[1].Group != game.Pieces[0].Group || game.Pieces[1].X != 1600 ||
            game.TryPlay(new(1, game.MinX, 0)))
            throw new Exception("Jigsaw pieces should snap together and stay inside the workspace.");
        if (!game.TryPlay(new(1, 1090, 0)) || game.PlacedCount != 2 || game.TryPlay(new(0, 1, 1)))
            throw new Exception("The entire connected group should lock into the solved frame.");
        while (game.Hint() is Play hint)
            if (!game.TryPlay(hint)) throw new Exception("Jigsaw hint was illegal.");
        if (!game.IsWon || game.IsLost) throw new Exception("Completed jigsaw did not win.");
    }
}
