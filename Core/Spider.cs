namespace SolitaireCollection.Core;

public sealed class Spider : IRound
{
    public const int Stock = 10;
    private readonly List<Card>[] piles = Enumerable.Range(0, 11).Select(_ => new List<Card>()).ToArray();
    private readonly int[] hidden = new int[11];
    private readonly List<Suit> completed = [];
    private readonly HintHistory hints = new(Stock);

    public Spider(int seed, int option = 0)
    {
        Suit[] suits = option switch
        {
            0 => [Suit.Spades],
            1 => [Suit.Spades, Suit.Hearts],
            2 => Enum.GetValues<Suit>(),
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
        var deck = Enumerable.Range(0, 104).Select(i => new Card(suits[i / 13 % suits.Length], i % 13 + 1)).ToArray();
        new Random(seed).Shuffle(deck);
        for (int i = 0; i < 54; i++) piles[i % Stock].Add(deck[i]);
        for (int i = 0; i < Stock; i++) hidden[i] = piles[i].Count - 1;
        piles[Stock].AddRange(deck[54..]);
    }

    public IReadOnlyList<Card> Pile(int id) => piles[id].AsReadOnly();
    public int Hidden(int id) => hidden[id];
    public IReadOnlyList<Suit> Completed => completed.AsReadOnly();
    public int CompletedRuns => completed.Count;
    public int Score { get; private set; } = 500;
    public bool IsWon => completed.Count == 8;
    public bool IsLost => !IsWon && !LegalMoves().Any();

    private static bool Linked(Card upper, Card lower) =>
        upper.Suit == lower.Suit && upper.Rank == lower.Rank + 1;

    private int RunStart(int col)
    {
        var pile = piles[col];
        int i = pile.Count - 1;
        while (i > hidden[col] && Linked(pile[i - 1], pile[i])) i--;
        return i;
    }

    public bool CanPlay(Play action)
    {
        var (from, to, index) = action;
        if (from == Stock)
            return action == new Play(Stock) && piles[Stock].Count >= 10 && piles.Take(10).All(p => p.Count > 0);
        if (from is < 0 or >= Stock || to is < 0 or >= Stock || from == to) return false;
        if (index < hidden[from] || index >= piles[from].Count || index < RunStart(from)) return false;
        return piles[to].Count == 0 || piles[to][^1].Rank == piles[from][index].Rank + 1;
    }

    public bool TryPlay(Play action)
    {
        if (!CanPlay(action)) return false;
        var (from, to, index) = action;
        hints.Record(piles, from == Stock || index > 0 && index == hidden[from]);
        var source = piles[from];
        Score--;
        if (from == Stock)
        {
            for (int col = 0; col < Stock; col++)
            {
                piles[col].Add(source[^1]);
                source.RemoveAt(source.Count - 1);
                Resolve(col);
            }
        }
        else
        {
            int count = source.Count - index;
            piles[to].AddRange(source.GetRange(index, count));
            source.RemoveRange(index, count);
            Resolve(from);
            Resolve(to);
        }
        return true;
    }

    private void Resolve(int col)
    {
        var pile = piles[col];
        if (pile.Count - hidden[col] >= 13 && pile.Count - RunStart(col) == 13)
        {
            completed.Add(pile[^1].Suit);
            Score += 100;
            pile.RemoveRange(pile.Count - 13, 13);
        }
        if (hidden[col] > 0 && hidden[col] == pile.Count) hidden[col]--;
    }

    public IEnumerable<Play> LegalMoves()
    {
        if (CanPlay(new(Stock))) yield return new(Stock);
        for (int from = 0; from < Stock; from++)
        {
            if (piles[from].Count == 0) continue;
            for (int i = RunStart(from); i < piles[from].Count; i++)
                for (int to = 0; to < Stock; to++)
                    if (CanPlay(new(from, to, i))) yield return new(from, to, i);
        }
    }

    private int Priority(Play move)
    {
        var (from, to, index) = move;
        if (from == Stock) return 10;
        var target = piles[to];
        var source = piles[from];
        int value = target.Count > 0 ? 5 : 0;
        if (target.Count > 0 && target[^1].Suit == source[index].Suit)
        {
            // Among equal-rank destinations, extend the longest suited run.
            int joined = target.Count - RunStart(to) + source.Count - index;
            if (joined == 13) return 200;
            value += 40 + joined;
        }
        if (index == hidden[from] && index > 0) value += 60;
        else if (index > RunStart(from)) value -= 50;
        else if (index == 0) value += target.Count == 0 ? -100 : 30;
        return value;
    }

    public Play? Tap(int from, int index) => LegalMoves().Where(m => m.From == from && (from == Stock || m.Index == index))
        .OrderByDescending(Priority).Select(m => (Play?)m).FirstOrDefault();

    public Play? Hint()
    {
        var empty = Array.FindIndex(piles, 0, Stock, p => p.Count == 0);
        bool needDeal = piles[Stock].Count > 0 && Enumerable.Range(0, Stock).All(i => RunStart(i) <= 0);
        int? Value(Play m)
        {
            var (from, to, index) = m;
            if (from == Stock) return needDeal ? 200 : 0;
            var source = piles[from];
            var target = piles[to];
            if (target.Count == 0 && (index == 0 || to != empty)) return null;
            int size = source.Count - index;
            bool suited = target.Count > 0 && source[index].Suit == target[^1].Suit;
            if (suited && size + target.Count - RunStart(to) == 13) return 500;
            // Split a run only to make a deal possible or free a same-suit landing for another stack.
            if (index > RunStart(from))
            {
                if (target.Count == 0) return piles[Stock].Count > 0 ? (needDeal ? 200 : -15) - size : null;
                if (!suited)
                    for (int i = 0; i < Stock; i++)
                        if (i != from && i != to && piles[i].Count > 0 && piles[i][RunStart(i)] == source[index])
                            return 5 - size;
                return null;
            }
            int value = suited ? 95 + size : target.Count == 0 ? 20 : 2;
            if (index == 0) value += 80;
            else if (index == hidden[from]) value += 85 - hidden[from] * 5;
            else
            {
                var next = source[index - 1];
                int start = index - 1;
                while (start > hidden[from] && Linked(source[start - 1], source[start])) start--;
                if (next.Rank == source[index].Rank + 1) value -= 20;
                for (int i = 0; i < Stock; i++)
                {
                    if (i == from || i == to || piles[i].Count == 0) continue;
                    if (Linked(next, piles[i][RunStart(i)]) || Linked(piles[i][^1], source[start])) value += 25;
                }
            }
            return value;
        }
        return hints.Best(piles, LegalMoves(), Value);
    }
}
