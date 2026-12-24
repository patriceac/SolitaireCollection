using SolitaireCollection.Core;

internal static class ColumnGameTests
{
    public static void Run()
    {
        // The player can start clubs on the right. Taps and saved moves must follow that choice.
        var deal = new Session(GameKind.Klondike, seed: 55);
        var clubs = new Play(3, 10, 3);
        if (!deal.TryPlay(clubs) || deal.TryPlay(new(10, 7, 0)) ||
            ((Klondike)deal.Round).Tap(5, 5) != new Play(5, 10, 5) ||
            !deal.TryPlay(new(5, 10, 5)) || ((Klondike)Session.Restore(deal.Save()).Round).Pile(10).Count != 2)
            throw new Exception("Klondike must keep the foundation chosen for each ace.");

        // This deal exposes 9C-8D, a red ten and the ace of hearts.
        var free = new FreeCell(2);
        var pair = new Play(4, 7, 4);
        if (!free.CanPlay(pair)) throw new Exception("FreeCell pair should fit.");
        for (int i = 0; i < 4; i++)
            if (!free.TryPlay(new(i, 8 + i, 6))) throw new Exception("Empty cell rejected a card.");
        if (free.CanPlay(pair) || free.Tap(10, 0) is not Play ace ||
            !free.TryPlay(ace) || !free.TryPlay(pair) || free.Pile(7).Count != 8)
            throw new Exception("A two-card transfer needs a spare cell or column.");

        // The ranks in this deal stay the same between difficulty levels.
        for (int option = 0; option <= 2; option++)
        {
            var spider = new Spider(1, option);
            var deck = Enumerable.Range(0, 11).SelectMany(spider.Pile).ToArray();
            if (deck.Length != 104 || deck.Select(c => c.Suit).Distinct().Count() != 1 << option ||
                !spider.TryPlay(new(0, 1, 5)) || spider.Hidden(0) != 4 ||
                spider.TryPlay(new(1, 4, 5)) != (option == 0))
                throw new Exception("Spider should allow a mixed pair but only carry suited runs.");
            for (int i = 0; i < 5; i++)
                if (!spider.TryPlay(new(10))) throw new Exception("Spider deal failed.");
            if (spider.TryPlay(new(10)) || spider.Pile(10).Count != 0 ||
                spider.Hint() is Play hint && !spider.CanPlay(hint))
                throw new Exception("Spider accepted a missing stock or suggested an invalid move.");
        }
    }
}
