namespace Poker;

public enum HandCategory
{
    HighCard, Pair, TwoPair, ThreeOfAKind, Straight, Flush, FullHouse, FourOfAKind, StraightFlush
}

/// <summary>The strength of a poker hand. A higher score wins, equal scores split the pot.</summary>
public readonly record struct HandValue(int Score) : IComparable<HandValue>
{
    private const int CategoryShift = 20;

    public HandCategory Category => (HandCategory)(Score >> CategoryShift);

    public int CompareTo(HandValue other) => Score.CompareTo(other.Score);

    public string Name =>
        Category == HandCategory.StraightFlush && ((Score >> 16) & 0xF) == (int)Rank.Ace
            ? "Royal Flush"
            : Category switch
            {
                HandCategory.HighCard => "High Card",
                HandCategory.Pair => "Pair",
                HandCategory.TwoPair => "Two Pair",
                HandCategory.ThreeOfAKind => "Three of a Kind",
                HandCategory.Straight => "Straight",
                HandCategory.Flush => "Flush",
                HandCategory.FullHouse => "Full House",
                HandCategory.FourOfAKind => "Four of a Kind",
                _ => "Straight Flush"
            };

    /// <summary>Packs the category and up to five tie-breaking ranks, most important first.</summary>
    internal static HandValue Of(HandCategory category, params int[] ranks)
    {
        int score = (int)category << CategoryShift;
        for (int i = 0; i < ranks.Length; i++)
            score |= ranks[i] << (16 - 4 * i);
        return new HandValue(score);
    }
}

public static class HandEvaluator
{
    /// <summary>Rates the best five-card hand that can be made from five to seven cards.</summary>
    public static HandValue Evaluate(IReadOnlyCollection<Card> cards)
    {
        if (cards.Count is < 5 or > 7)
            throw new ArgumentException("Need between five and seven cards.", nameof(cards));

        var flush = cards.GroupBy(c => c.Suit).FirstOrDefault(g => g.Count() >= 5)?
            .Select(c => (int)c.Rank).OrderByDescending(r => r).ToArray();

        if (flush != null && StraightHigh(flush) is int straightFlush)
            return HandValue.Of(HandCategory.StraightFlush, straightFlush);

        // Biggest groups first, then highest rank.
        var groups = cards.GroupBy(c => (int)c.Rank)
            .Select(g => (Rank: g.Key, Count: g.Count()))
            .OrderByDescending(g => g.Count).ThenByDescending(g => g.Rank)
            .ToArray();

        int[] Kickers(int count, params int[] used) =>
            groups.Select(g => g.Rank).Except(used).OrderByDescending(r => r).Take(count).ToArray();

        int first = groups[0].Rank;

        if (groups[0].Count == 4)
            return HandValue.Of(HandCategory.FourOfAKind, [first, .. Kickers(1, first)]);

        if (groups[0].Count == 3 && groups[1].Count >= 2)
            return HandValue.Of(HandCategory.FullHouse, first, groups[1].Rank);

        if (flush != null)
            return HandValue.Of(HandCategory.Flush, flush.Take(5).ToArray());

        if (StraightHigh(groups.Select(g => g.Rank)) is int straight)
            return HandValue.Of(HandCategory.Straight, straight);

        if (groups[0].Count == 3)
            return HandValue.Of(HandCategory.ThreeOfAKind, [first, .. Kickers(2, first)]);

        if (groups[0].Count == 2 && groups[1].Count == 2)
        {
            int second = groups[1].Rank;
            return HandValue.Of(HandCategory.TwoPair, [first, second, .. Kickers(1, first, second)]);
        }

        if (groups[0].Count == 2)
            return HandValue.Of(HandCategory.Pair, [first, .. Kickers(3, first)]);

        return HandValue.Of(HandCategory.HighCard, Kickers(5));
    }

    /// <summary>The highest card of the best straight among these ranks, or null if there is none.</summary>
    private static int? StraightHigh(IEnumerable<int> ranks)
    {
        int mask = 0;
        foreach (int rank in ranks)
            mask |= 1 << rank;
        if ((mask & (1 << (int)Rank.Ace)) != 0)
            mask |= 1 << 1; // The ace also plays low: A-2-3-4-5.

        for (int high = (int)Rank.Ace; high >= 5; high--)
        {
            int run = 0b11111 << (high - 4);
            if ((mask & run) == run)
                return high;
        }
        return null;
    }
}
