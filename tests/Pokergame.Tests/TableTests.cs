using Poker;
using Xunit;

namespace Pokergame.Tests;

public class TableTests
{
    private static readonly PlayerAction Fold = new(ActionType.Fold);
    private static readonly PlayerAction Check = new(ActionType.Check);
    private static readonly PlayerAction Call = new(ActionType.Call);
    private static PlayerAction Raise(int to) => new(ActionType.Raise, to);

    private static Player Seat(int chips, params PlayerAction[] actions) => new($"P{chips}", chips, new Script(actions));
    private static Script ScriptOf(Player player) => (Script)player.Agent;

    [Fact]
    public void FoldingGivesTheBlindsToTheLastPlayer()
    {
        Player[] players = [Seat(1000, Fold), Seat(1000, Fold), Seat(1000)];

        new Table(players, new Deck()).PlayHand();

        Assert.Equal([1000, 900, 1100], players.Select(p => p.Chips));
    }

    [Fact]
    public void HeadsUpButtonPostsSmallBlindAndActsFirstOnlyBeforeTheFlop()
    {
        Player[] players = [Seat(1000, Call, Check, Check, Check), Seat(1000, Check, Check, Check, Check)];
        //                        p0 p1 p0 p1 | board
        var deck = new StackedDeck("As 2c Ad 7d Ks 9h 5c 4d 3h");

        new Table(players, deck).PlayHand();

        Assert.Equal(100, ScriptOf(players[0]).Turns[0].ToCall);
        Assert.Equal([1200, 800], players.Select(p => p.Chips));
    }

    [Fact]
    public void AllInsOfDifferentSizesMakeSidePots()
    {
        // Seat 0 is the button, seat 1 posts 100, seat 2 posts 200.
        Player[] players = [Seat(500, Raise(500)), Seat(1500, Raise(1500)), Seat(3000, Call)];
        //           p0 p1 p2 p0 p1 p2 | board
        var deck = new StackedDeck("As Ks Qs Ad Kd Qd 2c 7h 9s 4d 3c");

        new Table(players, deck).PlayHand();

        // Seat 0 wins 3 x 500, seat 1 wins the side pot of 2 x 1000, seat 2 keeps the rest.
        Assert.Equal([1500, 2000, 1500], players.Select(p => p.Chips));
    }

    [Fact]
    public void UncalledChipsAreReturned()
    {
        Player[] players = [Seat(5000, Raise(5000)), Seat(1000, Call)];
        var deck = new StackedDeck("2c As 7d Ad Ks 9h 5c 4d 3h");

        new Table(players, deck).PlayHand();

        Assert.Equal([4000, 2000], players.Select(p => p.Chips));
    }

    [Fact]
    public void ShortAllInDoesNotReopenTheBetting()
    {
        // Button raises, small blind calls, big blind goes all-in for less than a full raise.
        Player[] players = [Seat(2000, Raise(600), Fold), Seat(2001, Call, Fold), Seat(700, Raise(700))];

        new Table(players, new Deck()).PlayHand();

        var second = ScriptOf(players[0]).Turns[1];
        Assert.False(second.CanRaise);
        Assert.Equal(100, second.ToCall);
    }

    [Fact]
    public void TiedHandsSplitThePot()
    {
        Player[] players =
        [
            Seat(1000, Call, Check, Check, Check),
            Seat(1000, Fold),
            Seat(1000, Check, Check, Check, Check),
        ];
        // The board is a royal flush, so both remaining players play it.
        var deck = new StackedDeck("2c 3c 4c 2d 3d 4d As Ks Qs Js Ts");

        new Table(players, deck).PlayHand();

        Assert.Equal([1050, 900, 1050], players.Select(p => p.Chips));
    }

    private class RandomAgent(Random random) : IPlayerAgent
    {
        public bool Connected { get; private set; } = true;
        public void Notify(string message) { }

        public PlayerAction Act(TurnOptions o)
        {
            if (random.Next(500) == 0)
                Connected = false;
            var type = (ActionType)random.Next(4);
            int to = random.Next(4) == 0 ? o.MaxRaiseTo : random.Next(o.MinRaiseTo, o.MaxRaiseTo + 1);
            return new PlayerAction(type, to); // Sometimes illegal on purpose.
        }
    }

    [Fact]
    public void RandomGamesAlwaysFinishAndNeverCreateChips()
    {
        for (int seed = 0; seed < 500; seed++)
        {
            var random = new Random(seed);
            var players = Enumerable.Range(0, random.Next(2, 17))
                .Select(i => new Player($"{i}", random.Next(1, 3000), new RandomAgent(random)))
                .ToList();
            int total = players.Sum(p => p.Chips);
            var table = new Table(players, new Deck());

            for (int hand = 0; players.Count(p => p.Chips > 0 && p.Agent.Connected) > 1; hand++)
            {
                Assert.True(hand < 10_000, $"Seed {seed} never finished.");
                table.PlayHand();
                Assert.All(players, p => Assert.True(p.Chips >= 0, $"Seed {seed}: negative chips."));
                int now = players.Sum(p => p.Chips);
                // Chips only vanish if every player left in a hand disconnects.
                Assert.True(now == total || (now < total && players.Any(p => !p.Agent.Connected)), $"Seed {seed}");
                total = now;
            }
        }
    }
}
