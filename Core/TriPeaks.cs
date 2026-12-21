namespace SolitaireCollection.Core;

public sealed class TriPeaks : IRound
{
    public const int Stock = 28, Waste = 29;
    private readonly Card?[] cards;
    private readonly Stack<Card> stock;
    private Card waste;

    public IReadOnlyList<Card?> Layout { get; }
    public bool FaceUp { get; }
    public int StockCount => stock.Count;
    public Card? WasteCard => waste;
    public int Streak { get; private set; }
    public int Score { get; private set; }
    public bool IsWon => cards[0] is null && cards[1] is null && cards[2] is null;
    public bool IsLost => !IsWon && !LegalMoves().Any();

    public TriPeaks(int seed, int option = 0)
    {
        if (option is not (0 or 1)) throw new ArgumentOutOfRangeException(nameof(option));
        FaceUp = option == 1;
        (cards, stock) = PeakDeck.Deal(seed);
        Layout = Array.AsReadOnly(cards);
        waste = stock.Pop();
    }

    public bool IsExposed(int id)
    {
        if (id is < 0 or >= Stock || !cards[id].HasValue) return false;
        if (id >= 18) return true;
        // Three peaks of 1, 2 and 3 cards share a continuous bottom row of ten.
        int left = id switch
        {
            < 3 => 3 + 2 * id,
            < 9 => 9 + (id - 3) + (id - 3) / 2,
            _ => id + 9
        };
        return cards[left] is null && cards[left + 1] is null;
    }

    public bool CanPlay(Play action)
    {
        if (IsWon || action.To != -1 || action.Index != -1) return false;
        if (action.From == Stock) return StockCount > 0;
        return IsExposed(action.From) && Math.Abs(cards[action.From]!.Value.Rank - waste.Rank) is 1 or 12;
    }

    public Play? Tap(int id) => CanPlay(new(id)) ? new Play(id) : null;

    public IEnumerable<Play> LegalMoves()
    {
        for (int id = 0; id <= Stock; id++)
            if (CanPlay(new(id))) yield return new Play(id);
    }

    public Play? Hint() => LegalMoves().Select(m => (Play?)m).FirstOrDefault();

    public bool TryPlay(Play action)
    {
        if (!CanPlay(action)) return false;
        if (action.From == Stock)
        {
            waste = stock.Pop();
            Streak = 0;
        }
        else
        {
            waste = cards[action.From]!.Value;
            cards[action.From] = null;
            Score += 10 * ++Streak;
            if (action.From < 3) Score += 100;
            if (IsWon) Score += 10 * StockCount;
        }
        return true;
    }
}
