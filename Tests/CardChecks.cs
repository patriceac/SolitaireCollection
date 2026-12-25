using SolitaireCollection.Core;

internal static class CardChecks
{
    public static void Run()
    {
        var draw = new Session(GameKind.Klondike, 1, 2);
        if (!draw.TryPlay(new(Klondike.Stock)) || !draw.TryPlay(new(Klondike.Stock)) ||
            !draw.TryPlay(new(Klondike.Waste, 6, 5)) || ((Klondike)draw.Round).WasteSpread != 2 ||
            !draw.Undo() || ((Klondike)draw.Round).WasteSpread != 3 ||
            !draw.Redo() || ((Klondike)draw.Round).WasteSpread != 2)
            throw new Exception("Playing from a draw-three packet should not fan cards from earlier packets.");

        var spider = new Spider(0, 1);
        for (int i = 0; i < 8; i++) spider.TryPlay(spider.Hint()!.Value);
        if (spider.Tap(4, 5) != new Play(4, 6, 5))
            throw new Exception("Spider should extend the longer of two suited runs.");

        var free = new FreeCell(0);
        if (!free.TryPlay(new(0, 8, 6)) || free.Tap(8, 0) != null || !free.CanPlay(new(8, 9, 0)))
            throw new Exception("Moving between free cells should require an explicit destination.");

        if (new Pyramid(1).Tap(Pyramid.StockFace) != new Play(Pyramid.Stock) ||
            new Pyramid(0).Tap(Pyramid.StockFace) != new Play(Pyramid.StockFace, 23))
            throw new Exception("Only an unmatched stock card can be tapped to advance Pyramid.");

        var peaks = new Session(GameKind.TriPeaks, seed: 0);
        if (peaks.SolutionLength() is null || peaks.Moves != 0)
            throw new Exception("TriPeaks should find a winning branch without disturbing the live position.");
    }
}
