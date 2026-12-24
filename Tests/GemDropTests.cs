using SolitaireCollection.Core;

internal static class GemDropTests
{
    public static void Run()
    {
        var game = new GemDrop(3);
        int moves = game.MovesLeft;
        if (game.TryPlay(new(3)) || game.TryPlay(new(21, 22)) || game.MovesLeft != moves)
            throw new Exception("A lone gem or a swap should not consume a Gem Drop move.");

        if (game.Preview(new(21)) is not { GroupSize: 8, Created: GemDrop.Power.Star } ||
            !game.TryPlay(new(21)) || game.MovesLeft != moves + 1 || game.Blockers != 5 ||
            game.Fireballs != 2 || game.Collected != 0 || !game.Grid.Any(c => c.Special == GemDrop.Power.Star))
            throw new Exception("A large mission match should break nearby stones and award a star, moves and a fireball.");

        var hard = new GemDrop(1, 2);
        int stone = Enumerable.Range(0, hard.Grid.Count).First(i => hard.Grid[i].Armor == 2);
        int blockers = hard.Blockers;
        moves = hard.MovesLeft;
        if (hard.TryPlay(new(stone)) || !hard.TryPlay(new(GemDrop.Fireball, stone)) ||
            hard.Grid[stone].Color == 0 || hard.Blockers != blockers - 1 || hard.MovesLeft != moves ||
            hard.Fireballs != 0 || hard.TryPlay(new(GemDrop.Fireball, stone)))
            throw new Exception("One fireball should break a reinforced blocker without spending a move.");

        var tall = new GemDrop(0, GemDrop.Classic);
        if (tall.Columns != 11 || tall.Rows != 14 || tall.Grid.Count != 154 ||
            !tall.TryPlay(new(81)) || tall.Fireballs != 3 || tall.MovesLeft != 29)
            throw new Exception("Tile 81 on the tall board must not fire the launcher.");

        var quest = new GemDrop(0, GemDrop.Classic);
        int log = Enumerable.Range(0, quest.Grid.Count).First(i => quest.Grid[i].Armor > 1);
        if (!quest.TryPlay(new(GemDrop.Fireball, log)) || quest.Fireballs != 2 || quest.Grid[log].Armor != 0)
            throw new Exception("A fireball should break a reinforced log.");
        bool bonus = false;
        for (int i = 0; i < 40 && (!bonus || quest.Fireballs < 3); i++)
        {
            moves = quest.MovesLeft;
            if (quest.Hint() is not Play action || !quest.TryPlay(action))
                throw new Exception("Gem Drop Classic offered no playable hint.");
            bonus |= quest.MovesLeft == moves + 19;
        }
        if (!bonus || quest.Fireballs != 3 || quest.Activated >= 10 || quest.Collected >= 50)
            throw new Exception("Classic missions should award moves and recharge the three-shot launcher.");
    }
}
