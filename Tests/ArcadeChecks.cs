using SolitaireCollection.Core;

internal static class ArcadeChecks
{
    public static void Run()
    {
        var puzzle = new Jigsaw(7);
        if (!puzzle.TryPlay(new(0, 600, 500)) || puzzle.SnapTarget(new(1, 1550, 550)) != new Play(1, 1600, 500)
            || puzzle.SnapTarget(new(1, 1200, 550)) != null || puzzle.PlacedCount != 0)
            throw new Exception("Jigsaw should predict a nearby join without moving either piece.");

        var game = new Blocks(12, 1);
        if (!game.TryPlay(new(0, 9)) || !game.TryPlay(new(1, 12)) ||
            game.PreviewLines(new(2, 16)) != (1 << 2, 0) || game.Lines != 0)
            throw new Exception("The line preview should include occupied blockers without clearing the row.");

        var classic = new Blocks(10, Blocks.Classic);
        Play[] setup = [new(0,0), new(0,4), new(0,7), new(0,38), new(1,5), new(2,37), new(1,3),
            new(0,68), new(0,36), new(0,4), new(0,66), new(0,6), new(1,66), new(1,10), new(1,87),
            new(2,2), new(2,85), new(2,83), new(2,14), new(2,7), new(2,25)];
        if (!setup.All(classic.TryPlay)) throw new Exception("Classic Blocks setup diverged.");
        int score = classic.Score;
        if (!classic.TryPlay(new(1,7)) || classic.Score != score + 11 || classic.Multiplier != 3 ||
            !classic.TryPlay(new(0,46)) || classic.Score != score + 43 || classic.Multiplier != 5 ||
            !classic.TryPlay(new(1,0)) || classic.Multiplier != 1)
            throw new Exception("Classic should apply the displayed line multiplier and reset after an empty turn.");

        var jewel = new Jewel(3, Jewel.Classic);
        var swap = new Play(27, 28);
        ulong preview = jewel.Preview(swap);
        if (preview == 0 || !jewel.TryPlay(swap) || jewel.Waves[0].Removed != preview)
            throw new Exception("Jewel must highlight exactly the first clearing wave.");

        var straight = new Bubble(2, Bubble.Classic);
        if (!straight.TryPlay(new(Bubble.Shoot, -410)) || straight.Matched != 3 || straight.Score != 30 || straight.ShotsLeft != 59)
            throw new Exception("Classic should award ten points per ordinary pop and spend one shot.");

        var bubble = new Bubble(13, Bubble.Classic);
        foreach (int angle in new[] { -410, -120, -410, -610, -270 })
        {
            var (group, dropped) = bubble.Preview(bubble.Trace(angle)!);
            int before = bubble.Score;
            if (!bubble.TryPlay(new(Bubble.Shoot, angle)) ||
                bubble.Score - before != (group.Count >= 3 ? 10 * (group.Count + dropped) : 0))
                throw new Exception("Bubble preview and shot disagree on detached groups.");
        }
    }
}
