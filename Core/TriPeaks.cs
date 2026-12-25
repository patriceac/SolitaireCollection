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

    // Three peaks of 1, 2 and 3 cards share a continuous bottom row of ten.
    private static int Left(int id) => id switch
    {
        < 3 => 3 + 2 * id,
        < 9 => 9 + (id - 3) + (id - 3) / 2,
        _ => id + 9
    };

    public bool IsExposed(int id) => id is >= 0 and < Stock && cards[id].HasValue &&
        (id >= 18 || cards[Left(id)] is null && cards[Left(id) + 1] is null);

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

    public Play? Hint()
    {
        // Different choices of the same rank often open different peaks. Search on
        // a bit mask so a hint can find a winning continuation without altering the deal.
        var choices = LegalMoves().ToArray();
        if (choices.Length < 2) return choices.Length == 0 ? null : choices[0];
        int remaining = 0;
        for (int i = 0; i < Stock; i++) if (cards[i].HasValue) remaining |= 1 << i;
        var deck = stock.ToArray();
        var seen = new HashSet<(int, int, int)>();
        bool Wins(int mask, int rank, int drawn)
        {
            if (mask == 0) return true;
            if (seen.Count >= 3000 || !seen.Add((mask, rank, drawn))) return false;
            for (int bits = mask; bits != 0; bits &= bits - 1)
            {
                int id = System.Numerics.BitOperations.TrailingZeroCount(bits);
                if (id < 18 && (mask & (3 << Left(id))) != 0) continue;
                int next = cards[id]!.Value.Rank;
                if (Math.Abs(next - rank) is 1 or 12 && Wins(mask ^ (1 << id), next, drawn)) return true;
            }
            return drawn < deck.Length && Wins(mask, deck[drawn].Rank, drawn + 1);
        }
        foreach (var choice in choices)
            if (choice.From == Stock ? Wins(remaining, deck[0].Rank, 1) :
                Wins(remaining ^ (1 << choice.From), cards[choice.From]!.Value.Rank, 0)) return choice;
        return choices[0];
    }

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
