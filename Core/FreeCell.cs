namespace SolitaireCollection.Core;

public sealed class FreeCell : IRound
{
    public const int Cell = 8, Foundation = 12;
    private readonly List<Card>[] piles = Enumerable.Range(0, 16).Select(_ => new List<Card>()).ToArray();
    private readonly HintHistory hints = new(Foundation);
    private int home;

    public FreeCell(int seed, int option = 0)
    {
        var deck = Enumerable.Range(0, 52).Select(i => new Card((Suit)(i / 13), i % 13 + 1)).ToArray();
        new Random(seed).Shuffle(deck);
        for (int i = 0; i < deck.Length; i++) piles[i % 8].Add(deck[i]);
    }

    public IReadOnlyList<Card> Pile(int id) => piles[id].AsReadOnly();
    public int Hidden(int id) => 0;
    public int Score => home * 10;
    public bool IsWon => home == 52;
    public bool IsLost => !IsWon && !LegalMoves().Any();

    private static bool Fits(Card upper, Card lower) =>
        upper.Rank == lower.Rank + 1 && upper.IsRed != lower.IsRed;

    private int Capacity(int to)
    {
        int size = 1;
        for (int i = Cell; i < Foundation; i++)
            if (piles[i].Count == 0) size++;
        // A spare column doubles the run that can be transported using single-card moves.
        for (int i = 0; i < Cell; i++)
            if (i != to && piles[i].Count == 0) size *= 2;
        return size;
    }

    public bool CanPlay(Play action)
    {
        var (from, to, index) = action;
        if (from is < 0 or >= Foundation || to is < 0 or > 15 || from == to) return false;
        var source = piles[from];
        var target = piles[to];
        if (index < 0 || index >= source.Count) return false;
        var card = source[index];
        int count = source.Count - index;
        if (to >= Foundation)
            return count == 1 && to == Foundation + (int)card.Suit && card.Rank == target.Count + 1;
        if (to >= Cell) return count == 1 && target.Count == 0;
        if (target.Count > 0 && !Fits(target[^1], card)) return false;
        if (count > 1 && count > Capacity(to)) return false;
        for (int i = index + 1; i < source.Count; i++)
            if (!Fits(source[i - 1], source[i])) return false;
        return true;
    }

    public bool TryPlay(Play action)
    {
        if (!CanPlay(action)) return false;
        hints.Record(piles, action.To >= Foundation);
        var (from, to, index) = action;
        var source = piles[from];
        int count = source.Count - index;
        piles[to].AddRange(source.GetRange(index, count));
        source.RemoveRange(index, count);
        if (to >= Foundation) home++;
        return true;
    }

    public IEnumerable<Play> LegalMoves()
    {
        for (int from = 0; from < Foundation; from++)
        {
            var source = piles[from];
            for (int i = source.Count - 1; i >= 0; i--)
            {
                if (i + 1 < source.Count && !Fits(source[i], source[i + 1])) break;
                for (int to = 0; to < 16; to++)
                    if (CanPlay(new(from, to, i))) yield return new(from, to, i);
            }
        }
    }

    public Play? AutoFinishStep()
    {
        for (int from = 0; from < Foundation; from++)
        {
            if (piles[from].Count == 0) continue;
            var card = piles[from][^1];
            var move = new Play(from, Foundation + (int)card.Suit, piles[from].Count - 1);
            if (!CanPlay(move)) continue;
            // Both opposite-color cards that might need this card as a base are already home.
            int a = card.IsRed ? (int)Suit.Clubs : (int)Suit.Diamonds;
            int b = card.IsRed ? (int)Suit.Spades : (int)Suit.Hearts;
            if (card.Rank <= 2 || Math.Min(piles[Foundation + a].Count, piles[Foundation + b].Count) >= card.Rank - 1)
                return move;
        }
        return null;
    }

    private int Priority(Play move)
    {
        var (from, to, index) = move;
        if (to >= Foundation) return 100;
        int value = to >= Cell ? 0 : piles[to].Count == 0 ? 10 : 30;
        if (from >= Cell || index == 0) value += 20;
        else
        {
            var next = piles[from][index - 1];
            if (next.Rank == piles[Foundation + (int)next.Suit].Count + 1) value += 50;
            else if (Fits(next, piles[from][index])) value -= 30;
            else value += 14 - next.Rank;
        }
        return value;
    }

    // A tap should not merely swap two equivalent empty spaces. Explicit drags still can.
    public Play? Tap(int from, int index) => LegalMoves().Where(m => m.From == from && m.Index == index &&
        (m.To >= Foundation || index > 0 || piles[m.To].Count > 0 || (from < Cell) != (m.To < Cell)))
        .OrderByDescending(Priority).Select(m => (Play?)m).FirstOrDefault();

    public Play? Hint()
    {
        if (AutoFinishStep() is Play up) return up;
        int empty = Array.FindIndex(piles, 0, Cell, p => p.Count == 0);
        int free = Array.FindIndex(piles, Cell, 4, p => p.Count == 0);
        int? Value(Play m)
        {
            if (m.To >= Foundation) return 300;
            bool join = m.To < Cell && piles[m.To].Count > 0;
            if (m.To >= Cell && (m.From >= Cell || m.To != free)) return null;
            if (m.To < Cell && !join && (m.To != empty || m.Index == 0 && m.From < Cell)) return null;
            int value = join ? 60 : m.To < Cell ? 0 : -20;
            if (m.From >= Cell) return value + (join ? 65 : 10);
            if (m.Index == 0) return value + 80;
            var source = piles[m.From];
            if (Fits(source[m.Index - 1], source[m.Index])) value -= 65;
            // Favor unburying the next foundation cards, weighted by how close they are.
            for (int i = m.Index - 1; i >= 0; i--)
            {
                var card = source[i];
                int distance = card.Rank - piles[Foundation + (int)card.Suit].Count;
                value += (distance == 1 ? 80 : 24 / distance) / (m.Index - i);
            }
            return value;
        }
        return hints.Best(piles, LegalMoves(), Value);
    }
}

// Exact card order after a proposed transfer. A new deal, reveal or foundation move
// starts a fresh set, so a hint cannot take the player back around the same cycle.
internal sealed class HintHistory(int count)
{
    private readonly HashSet<string> visited = [];

    public void Record(List<Card>[] piles, bool advanced)
    {
        if (advanced) visited.Clear();
        else visited.Add(Key(piles, new(-1)));
    }

    public Play? Best(List<Card>[] piles, IEnumerable<Play> moves, Func<Play, int?> value)
    {
        int best = int.MinValue;
        Play? hint = null;
        foreach (var m in moves)
            if (value(m) is int v && v > best && (m.To < 0 || !visited.Contains(Key(piles, m))))
                (best, hint) = (v, m);
        return hint;
    }

    private string Key(List<Card>[] piles, Play move)
    {
        Span<char> key = stackalloc char[104 + count];
        int n = 0;
        for (int id = 0; id < count; id++)
        {
            for (int i = 0; i < (id == move.From ? move.Index : piles[id].Count); i++)
                key[n++] = (char)(piles[id][i].Rank + (int)piles[id][i].Suit * 13);
            if (id == move.To)
                for (int i = move.Index; i < piles[move.From].Count; i++)
                    key[n++] = (char)(piles[move.From][i].Rank + (int)piles[move.From][i].Suit * 13);
            key[n++] = '|';
        }
        return new string(key[..n]);
    }
}
