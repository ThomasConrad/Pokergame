using System.Security.Cryptography;

namespace Poker;

public enum Suit { Spades, Hearts, Clubs, Diamonds }

public enum Rank { Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack, Queen, King, Ace }

public readonly record struct Card(Rank Rank, Suit Suit)
{
    public override string ToString() => $"{Rank} of {Suit}";
}

public class Deck
{
    private readonly Card[] cards;
    private int next;

    public Deck()
    {
        cards = (from suit in Enum.GetValues<Suit>()
                 from rank in Enum.GetValues<Rank>()
                 select new Card(rank, suit)).ToArray();
    }

    /// <summary>A deck that deals the given cards in order. Used by the tests.</summary>
    public Deck(IEnumerable<Card> stacked) => cards = stacked.ToArray();

    public virtual void Shuffle()
    {
        next = 0;
        for (int i = cards.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }

    public Card Deal() => cards[next++];
}
