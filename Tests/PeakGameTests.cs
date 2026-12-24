using SolitaireCollection.Core;

internal static class PeakGameTests
{
    public static void Run()
    {
        var pyramid = new Pyramid(101);
        if (pyramid.IsExposed(15) || !pyramid.TryPlay(new(21, 22)) || !pyramid.IsExposed(15))
            throw new Exception("Removing both supporting cards should expose the next row.");

        var two = new Pyramid(6, 1);
        if (!two.TryPlay(new(Pyramid.Stock)) || !two.TryPlay(new(Pyramid.Stock)) ||
            !two.TryPlay(new(Pyramid.Waste, Pyramid.PreviousWaste)) || two.WasteCard != null)
            throw new Exception("A pair of waste cards should clear together.");

        var session = new Session(GameKind.Pyramid, seed: 6);
        var table = (Pyramid)session.Round;
        var first = table.StockCard;
        if (first == null || !session.TryPlay(new(Pyramid.Stock)) || first != table.WasteCard ||
            !session.TryPlay(new(Pyramid.StockFace, Pyramid.Waste)) || table.StockCount != 22 ||
            table.WasteCard != null || !session.Undo() || !Session.Restore(session.Save()).Redo())
            throw new Exception("The exposed stock must pair with the waste and survive undo and replay.");

        var passes = new Pyramid(0);
        for (int i = 0; i < 3 * 24 + 2; i++)
            if (!passes.TryPlay(new(Pyramid.Stock))) throw new Exception("Stock ran out early.");
        if (passes.Pass != 3 || passes.TryPlay(new(Pyramid.Stock)))
            throw new Exception("Pyramid allowed a fourth pass.");

        var peaks = new TriPeaks(9);
        if (Math.Abs(peaks.WasteCard!.Value.Rank - peaks.Layout[21]!.Value.Rank) != 12 ||
            !peaks.TryPlay(new(21)) || peaks.Streak != 1 || peaks.IsExposed(12) ||
            !peaks.TryPlay(new(TriPeaks.Stock)) || peaks.Streak != 0)
            throw new Exception("TriPeaks should wrap ace to king and reset the streak on draw.");
    }
}
