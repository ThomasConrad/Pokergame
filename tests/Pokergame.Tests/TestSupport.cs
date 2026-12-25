using Poker;

namespace Pokergame.Tests;

internal static class TestCards
{
    public static Card[] FullDeck() =>
        (from suit in Enum.GetValues<Suit>() from rank in Enum.GetValues<Rank>() select new Card(rank, suit)).ToArray();

    /// <summary>Parses cards written like "As Td 2c".</summary>
    public static Card[] Parse(string cards) => cards.Split(' ')
        .Select(c => new Card((Rank)("23456789TJQKA".IndexOf(c[0]) + 2), (Suit)"shcd".IndexOf(c[1])))
        .ToArray();
}

/// <summary>A deck that keeps the order it was given.</summary>
internal class StackedDeck(string cards) : Deck(TestCards.Parse(cards))
{
    public override void Shuffle() { }
}

internal class Script(params PlayerAction[] actions) : IPlayerAgent
{
    private readonly Queue<PlayerAction> queue = new(actions);
    public List<TurnOptions> Turns { get; } = [];
    public bool Connected => true;
    public void Notify(string message) { }

    public PlayerAction Act(TurnOptions options)
    {
        Turns.Add(options);
        var action = queue.Dequeue();
        if (!options.Allows(action))
            throw new InvalidOperationException($"{action} is not allowed: {options}");
        return action;
    }
}
