namespace SolitaireCollection.Core;

public enum Suit { Clubs, Diamonds, Hearts, Spades }

public readonly record struct Card(Suit Suit, int Rank)
{
    public bool IsRed => Suit is Suit.Diamonds or Suit.Hearts;
}

public sealed class Klondike : IRound
{
    public const int Foundation = 7, Waste = 11, Stock = 12;
    private readonly List<Card>[] piles = Enumerable.Range(0, 13).Select(_ => new List<Card>()).ToArray();
    private readonly int[] hidden = [0, 1, 2, 3, 4, 5, 6];
    public int DrawCount { get; }
    public bool Vegas { get; }
    public int Score { get; private set; }
    public int Passes { get; private set; }
    // Draw-three spreads only the current packet. Earlier packets stay squared underneath it.
    public int WasteSpread { get; private set; }
    public bool IsWon => piles[7].Count + piles[8].Count + piles[9].Count + piles[10].Count == 52;
    public bool IsLost => !IsWon && !LegalMoves().Any(m => m.From != Stock &&
        (m.From >= Foundation || m.Index > 0 || m.To >= Foundation || piles[m.To].Count > 0)) &&
        !ProductiveDraw();
    public IReadOnlyList<Card> Pile(int id) => piles[id].AsReadOnly();
    public int Hidden(int id) => id < Foundation ? hidden[id] : 0;

    public Klondike(int seed, int option = 0)
    {
        if (option is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(option));
        DrawCount = option % 2 == 0 ? 1 : 3;
        Vegas = option >= 2;
        Score = Vegas ? -52 : 0;
        var deck = Enumerable.Range(0, 52).Select(i => new Card((Suit)(i / 13), i % 13 + 1)).ToArray();
        new Random(seed).Shuffle(deck);
        int next = 0;
        for (int row = 0; row < Foundation; row++)
            for (int col = row; col < Foundation; col++)
                piles[col].Add(deck[next++]);
        piles[Stock].AddRange(deck[next..]);
    }

    public bool CanPlay(Play move)
    {
        var (from, to, index) = move;
        if (from == Stock)
            return move == new Play(Stock) && (piles[Stock].Count > 0 ||
                piles[Waste].Count > 0 && (!Vegas || Passes < DrawCount - 1));
        if (from is < 0 or > Waste || to is < 0 or >= Waste || from == to || IsWon) return false;
        var source = piles[from];
        if (index < 0 || index >= source.Count) return false;
        if (from < Foundation ? index < Hidden(from) : index != source.Count - 1) return false;
        var card = source[index];
        var target = piles[to];
        if (to >= Foundation)
            return (from < Foundation || from == Waste) && index == source.Count - 1 &&
                card.Rank == target.Count + 1 && (target.Count == 0 || target[^1].Suit == card.Suit);
        return target.Count == 0 ? card.Rank == 13 :
            target[^1].IsRed != card.IsRed && target[^1].Rank == card.Rank + 1;
    }

    public bool TryPlay(Play move)
    {
        if (!CanPlay(move)) return false;
        var (from, to, index) = move;
        if (from == Stock)
        {
            if (piles[Stock].Count == 0)
            {
                piles[Waste].Reverse();
                (piles[Stock], piles[Waste]) = (piles[Waste], piles[Stock]);
                WasteSpread = 0;
                Passes++;
                if (!Vegas) Score = Math.Max(0, Score - (DrawCount == 1 ? 100 : Passes >= 3 ? 20 : 0));
            }
            else
            {
                WasteSpread = Math.Min(DrawCount, piles[Stock].Count);
                for (int i = 0; i < WasteSpread; i++)
                {
                    piles[Waste].Add(piles[Stock][^1]);
                    piles[Stock].RemoveAt(piles[Stock].Count - 1);
                }
            }
            return true;
        }
        int count = piles[from].Count - index;
        piles[to].AddRange(piles[from].GetRange(index, count));
        piles[from].RemoveRange(index, count);
        if (from == Waste) WasteSpread = Math.Max(Math.Min(1, piles[Waste].Count), WasteSpread - 1);
        bool revealed = from < Foundation && index > 0 && index == hidden[from];
        if (revealed) hidden[from]--;
        if (Vegas) Score += to >= Foundation ? 5 : from is >= Foundation and < Waste ? -5 : 0;
        else
        {
            int points = to >= Foundation ? 10 : from == Waste ? 5 : from >= Foundation ? -15 : 0;
            Score = Math.Max(0, Score + points + (revealed ? 5 : 0));
        }
        return true;
    }

    // The first ace played into a pile chooses its suit. Existing deals keep the
    // foundation order recorded in their move history.
    private int Home(Suit suit)
    {
        int empty = -1;
        for (int i = Foundation; i < Waste; i++)
        {
            if (piles[i].Count == 0)
            {
                if (empty < 0) empty = i;
            }
            else if (piles[i][^1].Suit == suit) return i;
        }
        return empty;
    }

    public Play? ToFoundation(int from)
    {
        if (from != Waste && (from < 0 || from >= Foundation) || piles[from].Count == 0) return null;
        var pile = piles[from];
        var up = new Play(from, Home(pile[^1].Suit), pile.Count - 1);
        return CanPlay(up) ? up : null;
    }

    public IEnumerable<Play> LegalMoves()
    {
        for (int from = 0; from <= Waste; from++)
        {
            int count = piles[from].Count;
            if (count == 0) continue;
            if (ToFoundation(from) is Play up) yield return up;
            int first = from < Foundation ? hidden[from] : count - 1;
            for (int index = first; index < count; index++)
                for (int to = 0; to < Foundation; to++)
                    if (CanPlay(new(from, to, index))) yield return new(from, to, index);
        }
        if (CanPlay(new(Stock))) yield return new(Stock);
    }

    public Play? Tap(int from, int index) => LegalMoves().Where(m => m.From == from &&
        (from == Stock || m.Index == index)).Select(m => (Play?)m).FirstOrDefault();

    // Test a pass without disturbing the live stock. Draw-three piles can show different
    // cards on the next pass if a card has been used from the waste.
    private bool ProductiveDraw()
    {
        bool Fits(Card c)
        {
            if (c.Rank == piles[Home(c.Suit)].Count + 1) return true;
            for (int i = 0; i < Foundation; i++)
                if (piles[i].Count == 0 ? c.Rank == 13 :
                    piles[i][^1].Rank == c.Rank + 1 && piles[i][^1].IsRed != c.IsRed) return true;
            return false;
        }
        var stock = piles[Stock];
        var waste = piles[Waste];
        for (int n = stock.Count; n > 0; n -= DrawCount)
            if (Fits(stock[Math.Max(0, n - DrawCount)])) return true;
        if (Vegas && Passes >= DrawCount - 1) return false;
        int total = stock.Count + waste.Count;
        for (int n = 0; n < total; n += DrawCount)
        {
            int i = Math.Min(total, n + DrawCount) - 1;
            if (Fits(i < waste.Count ? waste[i] : stock[total - 1 - i])) return true;
        }
        return false;
    }

    public Play? Hint()
    {
        Play? best = null;
        int highest = 0;
        foreach (var m in LegalMoves())
        {
            if (m.From == Stock || m.From is >= Foundation and < Waste) continue;
            bool reveal = m.From < Foundation && m.Index == hidden[m.From] && m.Index > 0;
            int value;
            if (m.To >= Foundation) value = reveal ? 100 : 75;
            else if (reveal) value = 80 + m.Index;
            else if (m.From == Waste) value = 50;
            else if (m.Index == 0) value = piles[m.To].Count > 0 ? 40 : 0;
            else
            {
                // Splitting a run is useful if the underlying card can go straight home.
                var below = piles[m.From][m.Index - 1];
                value = below.Rank == piles[Home(below.Suit)].Count + 1 ? 60 : 0;
            }
            if (value > highest) (best, highest) = (m, value);
        }
        return best ?? (ProductiveDraw() ? new Play(Stock) : null);
    }

    public Play? AutoFinishStep()
    {
        if (piles[Stock].Count > 0 || piles[Waste].Count > 0 || hidden.Any(n => n != 0)) return null;
        for (int i = 0; i < Foundation; i++)
            if (ToFoundation(i) is Play up) return up;
        return null;
    }
}
