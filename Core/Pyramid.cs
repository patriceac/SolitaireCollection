namespace SolitaireCollection.Core;

public sealed class Pyramid : IRound
{
    // Stock advances the pile. Its exposed card has a separate move ID so saved draws replay unchanged.
    public const int Stock = 28, Waste = 29, PreviousWaste = 30, StockFace = 31, MaxPasses = 3;
    private readonly Card?[] cards;
    private readonly Stack<Card> stock;
    private readonly List<Card> waste = [];

    public IReadOnlyList<Card?> Layout { get; }
    public bool TwoWaste { get; }
    public int StockCount => stock.Count;
    public Card? StockCard => stock.TryPeek(out var card) ? card : null;
    public Card? WasteCard => waste.Count > 0 ? waste[^1] : null;
    public Card? PreviousWasteCard => TwoWaste && waste.Count > 1 ? waste[^2] : null;
    public int Pass { get; private set; } = 1;
    public int Score { get; private set; }
    public bool IsWon => cards[0] is null;
    public bool IsLost => !IsWon && !LegalMoves().Any();

    public Pyramid(int seed, int option = 0)
    {
        if (option is not (0 or 1)) throw new ArgumentOutOfRangeException(nameof(option));
        TwoWaste = option == 1;
        (cards, stock) = PeakDeck.Deal(seed);
        Layout = Array.AsReadOnly(cards);
    }

    private static int Row(int id) => ((int)Math.Sqrt(8 * id + 1) - 1) / 2;

    private Card? Available(int id)
    {
        if (id == StockFace) return StockCard;
        if (id == Waste) return WasteCard;
        if (id == PreviousWaste) return PreviousWasteCard;
        if (id is < 0 or >= Stock) return null;
        if (id >= 21) return cards[id];
        int left = id + Row(id) + 1;
        return cards[left] is null && cards[left + 1] is null ? cards[id] : null;
    }

    public bool IsExposed(int id) => Available(id).HasValue;

    public bool CanPlay(Play action)
    {
        var (from, to, index) = action;
        if (IsWon || index != -1) return false;
        if (from == Stock)
            return to == -1 && (StockCount > 0 || Pass < MaxPasses && waste.Count > 0);
        if (Available(from) is not Card card) return false;
        return to == -1 ? card.Rank == 13 :
            to != from && Available(to) is Card other && card.Rank + other.Rank == 13;
    }

    public Play? Tap(int id)
    {
        if (CanPlay(new(id))) return new Play(id);
        Play? match = null;
        for (int other = 0; other <= StockFace; other++)
        {
            if (!CanPlay(new(id, other))) continue;
            if (match.HasValue) return null; // Let the player choose between equal ranks.
            match = new Play(id, other);
        }
        // A stock card with no available partner can safely be advanced in one click.
        return match ?? (id == StockFace && StockCount > 0 && CanPlay(new(Stock)) ? new Play(Stock) : null);
    }

    public IEnumerable<Play> LegalMoves()
    {
        if (IsWon) yield break;
        for (int id = 0; id <= StockFace; id++)
        {
            if (!IsExposed(id)) continue;
            if (CanPlay(new(id))) yield return new Play(id);
            else
                for (int other = id + 1; other <= StockFace; other++)
                    if (CanPlay(new(id, other))) yield return new Play(id, other);
        }
        if (CanPlay(new(Stock))) yield return new Play(Stock);
    }

    public Play? Hint() => LegalMoves().Select(m => (Play?)m).FirstOrDefault();

    public bool TryPlay(Play action)
    {
        if (!CanPlay(action)) return false;
        if (action.From == Stock)
        {
            if (stock.TryPop(out var card)) waste.Add(card);
            else
            {
                for (int i = waste.Count - 1; i >= 0; i--) stock.Push(waste[i]);
                waste.Clear();
                Pass++;
            }
            return true;
        }

        // Remove the previous waste first so the top card keeps its index within the pile.
        Remove(Math.Max(action.From, action.To));
        if (action.To != -1) Remove(Math.Min(action.From, action.To));
        Score += 10;
        return true;
    }

    private void Remove(int id)
    {
        if (id == StockFace) { stock.Pop(); return; }
        if (id >= Waste)
        {
            waste.RemoveAt(waste.Count - (id == Waste ? 1 : 2));
            return;
        }
        cards[id] = null;
        int row = Row(id), start = row * (row + 1) / 2;
        for (int i = start; i <= start + row; i++)
            if (cards[i].HasValue) return;
        Score += 50;
    }
}
