using SolitaireCollection.Core;

internal static class JewelTests
{
    public static void Run()
    {
        static bool Settled(IReadOnlyList<int> cells) => Enumerable.Range(0, Jewel.Bank).All(i =>
            cells[i] is >= 1 and <= 5 && (i % 8 < 2 || cells[i] != cells[i - 1] || cells[i] != cells[i - 2]) &&
            (i < 16 || cells[i] != cells[i - 8] || cells[i] != cells[i - 16]));

        var single = new Jewel(0, Jewel.Classic);
        if (!Settled(single.Grid) || single.TryPlay(new(0, 63)) || !single.TryPlay(new(2, 10)) ||
            single.Score != 10 || single.Collected(4) != 3 || !Settled(single.Grid))
            throw new Exception("Classic Jewel must drop new gems after a three-match.");

        var session = new Session(GameKind.Jewel, Jewel.Classic, seed: 3);
        var game = (Jewel)session.Round;
        if (!session.TryPlay(new(27, 28)) || game.Waves.Count < 2 || game.Bonuses.Sum() == 0 || !session.Undo())
            throw new Exception("A long match should award a bonus and cascade as one move.");
        var replay = Session.Restore(session.Save());
        var other = (Jewel)replay.Round;
        if (!replay.Redo() || !game.Grid.SequenceEqual(other.Grid) || game.Score != other.Score ||
            !game.Bonuses.SequenceEqual(other.Bonuses)) throw new Exception("Jewel replay changed a cascade.");
        while (!other.IsWon && replay.Moves < 40)
            if (other.Hint() is not Play move || !replay.TryPlay(move) || !Settled(other.Grid))
                throw new Exception("A Jewel cascade left an unplayable board.");
        if (!other.IsWon || Jewel.Targets.Any(color => other.Collected(color) < Jewel.PerColor))
            throw new Exception("All three Jewel color goals are required.");
    }
}
