namespace SolitaireCollection.Core;

internal static class PeakDeck
{
    public static (Card?[] Layout, Stack<Card> Stock) Deal(int seed)
    {
        var deck = Enumerable.Range(0, 52).Select(i => new Card((Suit)(i / 13), i % 13 + 1)).ToArray();
        new Random(seed).Shuffle(deck);
        return (Array.ConvertAll(deck[..28], card => (Card?)card), new Stack<Card>(deck[28..]));
    }
}
