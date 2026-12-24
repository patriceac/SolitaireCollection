using SolitaireCollection.Core;

internal static class Mahjong3DTests
{
    public static void Run()
    {
        for (int level = 0; level < 3; level++)
        {
            var game = new Mahjong3D(42, level);
            int limit = game.TimeLimitSeconds, start = game.Remaining;
            if (game.Cubes.Any(c => c.Z == 0 && game.IsFree(c.Id) !=
                ((c.X == 0 || c.X == 3 + level) && (c.Y == 0 || c.Y == 3 + level))))
                throw new Exception("Only corners have two adjacent open sides on a full layer.");
            for (int i = 0; i < start / 2; i++)
            {
                if (i == 6 && !game.TryPlay(Mahjong3D.Shuffle)) throw new Exception("Shuffle failed.");
                if (game.Hint() is not Play pair || pair == Mahjong3D.Shuffle ||
                    !game.TryPlay(pair with { Index = i }) || game.TryPlay(pair))
                    throw new Exception("A Mahjong 3D deal must have a playable route of distinct pairs.");
                if (i == 1 && (game.Multiplier != 2 || game.ComboAt(10) != 1))
                    throw new Exception("Mahjong 3D combo timing failed.");
            }
            if (!game.IsWon || game.Hint() != null || game.TimeLimitSeconds != limit + (level + 1) * Mahjong3D.ClockBonus)
                throw new Exception("Mahjong 3D completion or time bonus failed.");
        }
        var classic = new Mahjong3D(42, Mahjong3D.Classic);
        int elapsed = 0;
        for (int level = 1; level <= 5; level++)
        {
            if (classic.Level != level || classic.TimeLimitSeconds != 210 + (level - 1) * 10 ||
                classic.Cubes.Count(c => c.Face == Mahjong3D.Clock) != 2)
                throw new Exception("Classic should carry its clock and one time pair across five towers.");
            int pairs = classic.Remaining / 2;
            for (int i = 0; i < pairs; i++)
                if (classic.Hint() is not Play pair || pair == Mahjong3D.Shuffle ||
                    !classic.TryPlay(pair with { Index = elapsed++ }))
                    throw new Exception("Each Classic tower needs a playable route.");
            if (level < 5 && (classic.IsWon || classic.ComboTicks(elapsed) == 0 || classic.ComboTicks(elapsed + 5) != 0))
                throw new Exception("The next tower should retain the running combo until it expires.");
        }
        if (!classic.IsWon || classic.TimeLimitSeconds != 260 || classic.Hint() != null)
            throw new Exception("Classic should end after all five towers.");
        var timed = new Mahjong3D(7);
        timed.UpdateClock(timed.TimeLimitSeconds);
        if (!timed.IsLost || timed.Hint() != null || timed.TryPlay(Mahjong3D.Shuffle))
            throw new Exception("Timed-out Mahjong 3D must stop accepting moves.");
    }
}
