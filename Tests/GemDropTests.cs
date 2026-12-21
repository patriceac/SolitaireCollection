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
    }
}
