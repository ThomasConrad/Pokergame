using Poker;
using Xunit;

namespace Pokergame.Tests;

public class HandEvaluatorTests
{
    private static HandValue Value(string cards) => HandEvaluator.Evaluate(TestCards.Parse(cards));

    [Theory]
    [InlineData("As Ks Qs Js Ts 2h 3d", "Royal Flush")]
    [InlineData("5h 4h 3h 2h Ah Kd Kc", "Straight Flush")]
    [InlineData("9s 9h 9c 9d 2s 3s 4s", "Four of a Kind")]
    [InlineData("9s 9h 9c 2d 2s 3s 4h", "Full House")]
    [InlineData("9s 9h 9c 2d 2s 2h 4h", "Full House")]
    [InlineData("As 9s 7s 4s 2s Kd Kc", "Flush")]
    [InlineData("As 2d 3c 4h 5s 9d 9c", "Straight")]
    [InlineData("As Kd Qc Jh Ts 2d 3c", "Straight")]
    [InlineData("Qs Kd Ac 2h 3s 7d 9c", "High Card")]
    [InlineData("5h 6h 7h 8h 9d 2h Ac", "Flush")]
    public void NamesHands(string cards, string expected) => Assert.Equal(expected, Value(cards).Name);

    [Theory]
    [InlineData("As Ad 7c 5h 3s", "Ks Kd Ac Qh Js")] // higher pair beats better kickers
    [InlineData("As Ad Kc 5h 3s", "Ah Ac Qc Jh Ts")] // kicker decides
    [InlineData("3s 3d 3c 2h 2s", "2d 2c 2h As Ad")] // full house ranks by the triple
    [InlineData("6s 5d 4c 3h 2s", "As 2d 3c 4h 5s")] // the wheel is the lowest straight
    [InlineData("As 9s 7s 4s 3s", "Ah 9h 7h 4h 2h")] // flush down to the last card
    public void ComparesHands(string better, string worse) => Assert.True(Value(better).CompareTo(Value(worse)) > 0);

    [Fact]
    public void SameRanksTie() => Assert.Equal(Value("As Kd 9c 5h 3s"), Value("Ah Kc 9d 5s 3h"));

    [Fact]
    public void EveryFiveCardHandFallsInTheKnownFrequencies()
    {
        var deck = TestCards.FullDeck();
        var counts = new int[9];
        var distinct = new HashSet<int>();
        for (int a = 0; a < 52; a++)
        for (int b = a + 1; b < 52; b++)
        for (int c = b + 1; c < 52; c++)
        for (int d = c + 1; d < 52; d++)
        for (int e = d + 1; e < 52; e++)
        {
            var value = HandEvaluator.Evaluate([deck[a], deck[b], deck[c], deck[d], deck[e]]);
            counts[(int)value.Category]++;
            distinct.Add(value.Score);
        }

        Assert.Equal([1302540, 1098240, 123552, 54912, 10200, 5108, 3744, 624, 40], counts);
        Assert.Equal(7462, distinct.Count); // the number of different poker hand strengths
    }

    [Fact]
    public void SevenCardsGiveTheBestFiveCardHand()
    {
        var random = new Random(1);
        var deck = TestCards.FullDeck();
        for (int round = 0; round < 20_000; round++)
        {
            var seven = deck.OrderBy(_ => random.Next()).Take(7).ToArray();
            var best = (from i in Enumerable.Range(0, 7)
                        from j in Enumerable.Range(i + 1, 6 - i)
                        select HandEvaluator.Evaluate(seven.Where((_, k) => k != i && k != j).ToArray())).Max();
            Assert.Equal(best, HandEvaluator.Evaluate(seven));
        }
    }
}
