using SolitaireCollection.Core;

internal static class BubbleTests
{
    public static void Run()
    {
        var game = new Bubble(13, Bubble.Classic);
        if (game.Cells.Count(c => c != 0) != 74 || game.Cells.Where(c => c != 0).Distinct().Count() != 3 ||
            !game.TryPlay(new(Bubble.Swap, 1)) || !game.TryPlay(new(Bubble.Swap, 1)) || game.ShotsLeft != 60)
            throw new Exception("Classic Bubble starts with seven rows and free color swaps.");
        foreach (int angle in new[] { -410, -120, -410, -610 })
            if (!game.TryPlay(new(Bubble.Shoot, angle))) throw new Exception("Classic bank shot failed.");
        if (game.Matched != 47 || game.ShotsLeft != 56 || !game.TryPlay(new(Bubble.Shoot, -270)) ||
            game.Matched != 50 || game.ShotsLeft != 65 || game.Score != 780)
            throw new Exception("Falling bubbles score, but only matches earn the 50-bubble bonus.");

        var misses = new Bubble(12, Bubble.Classic);
        var opening = misses.Cells.Take(7 * Bubble.Width).ToArray();
        foreach (int angle in new[] { -160, 160, 0, -300, 300, 120 })
            if (!misses.TryPlay(new(Bubble.Shoot, angle))) throw new Exception("Classic miss failed.");
        if (misses.ShotsLeft != 54 || misses.Score != 0 || !opening.SequenceEqual(misses.Cells.Take(opening.Length)))
            throw new Exception("Classic misses should spend ammunition without adding rows.");

        var empty = new Bubble(2, Bubble.Classic);
        var aim = new Random(2);
        for (int i = 0; i < 70; i++)
            if (!empty.TryPlay(new(Bubble.Shoot, aim.Next(-760, 761)))) throw new Exception("Shot ended early.");
        if (empty.ShotsLeft != 0 || !empty.IsLost || empty.TryPlay(new(Bubble.Shoot, 0)))
            throw new Exception("The launcher must stop when the last shot is spent.");
    }
}
