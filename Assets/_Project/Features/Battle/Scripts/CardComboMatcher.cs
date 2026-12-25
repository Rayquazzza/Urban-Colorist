using System.Collections.Generic;
using System.Linq;

public static class CardComboMatcher
{
    public static bool TryFindCards(PokerComboType combo, IReadOnlyList<Card> hand, out List<Card> result)
    {
        result = null;
        List<Card> playable = new List<Card>(hand);

        switch (combo)
        {
            case PokerComboType.HighCard:
                if (hand.Count == 0) return false;
                result = new List<Card> { hand.OrderBy(c => (int)c.Rank).First() };
                return true;

            case PokerComboType.Pair:
                return TryFindOfAKind(playable, 2, out result);

            case PokerComboType.TwoPair:
                return TryFindTwoPair(playable, out result);

            case PokerComboType.ThreeOfAKind:
                return TryFindOfAKind(playable, 3, out result);

            case PokerComboType.Straight:
                return TryFindStraight(playable, requireSameSuit: false, out result);

            case PokerComboType.Flush:
                return TryFindSameSuit(playable, 5, out result);

            case PokerComboType.FullHouse:
                return TryFindFullHouse(playable, out result);

            case PokerComboType.FourOfAKind:
                return TryFindOfAKind(playable, 4, out result);

            case PokerComboType.StraightFlush:
                return TryFindStraight(playable, requireSameSuit: true, out result);
        }

        return false;
    }

    private static bool TryFindOfAKind(List<Card> hand, int count, out List<Card> result)
    {
        result = null;
        var group = hand
            .GroupBy(c => c.Rank)
            .Where(g => g.Count() >= count)
            .OrderBy(g => (int)g.Key)
            .FirstOrDefault();

        if (group == null) return false;

        result = group.OrderBy(c => (int)c.Rank).Take(count).ToList();
        return true;
    }

    private static bool TryFindTwoPair(List<Card> hand, out List<Card> result)
    {
        result = null;
        var pairGroups = hand
            .GroupBy(c => c.Rank)
            .Where(g => g.Count() >= 2)
            .OrderBy(g => (int)g.Key)
            .Take(2)
            .ToList();

        if (pairGroups.Count < 2) return false;

        result = pairGroups.SelectMany(g => g.Take(2)).ToList();
        return true;
    }

    private static bool TryFindSameSuit(List<Card> hand, int count, out List<Card> result)
    {
        result = null;
        var group = hand
            .GroupBy(c => c.Suit)
            .Where(g => g.Count() >= count)
            .OrderBy(g => g.Min(c => (int)c.Rank))
            .FirstOrDefault();

        if (group == null) return false;

        result = group.OrderBy(c => (int)c.Rank).Take(count).ToList();
        return true;
    }

    private static bool TryFindStraight(List<Card> hand, bool requireSameSuit, out List<Card> result)
    {
        result = null;

        IEnumerable<IGrouping<Suit, Card>> candidateGroups = requireSameSuit
            ? hand.GroupBy(c => c.Suit)
            : new[] { new Grouping<Suit, Card>(default, hand) };

        foreach (var group in candidateGroups)
        {
            var bySingleRank = group
                .GroupBy(c => c.Rank)
                .ToDictionary(g => g.Key, g => g.First());

            if (bySingleRank.Count < 5) continue;

            // 1. On vérifie d'abord la quinte basse (A-2-3-4-5)
            Rank[] wheelRanks = { Rank.Ace, Rank.Two, Rank.Three, Rank.Four, Rank.Five };
            if (wheelRanks.All(r => bySingleRank.ContainsKey(r)))
            {
                result = wheelRanks.Select(r => bySingleRank[r]).ToList();
                return true;
            }

            // 2. Suites classiques de 2-3-4-5-6 jusqu'à 10-J-Q-K-A
            for (int startValue = (int)Rank.Two; startValue <= (int)Rank.Ten; startValue++)
            {
                bool allPresent = true;
                var window = new List<Card>(5);

                for (int offset = 0; offset < 5; offset++)
                {
                    var rank = (Rank)(startValue + offset);
                    if (!bySingleRank.TryGetValue(rank, out var card))
                    {
                        allPresent = false;
                        break;
                    }
                    window.Add(card);
                }

                if (allPresent)
                {
                    result = window;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryFindFullHouse(List<Card> hand, out List<Card> result)
    {
        result = null;

        var groups = hand.GroupBy(c => c.Rank).OrderBy(g => (int)g.Key).ToList();

        var threeGroup = groups.FirstOrDefault(g => g.Count() >= 3);
        if (threeGroup == null) return false;

        var pairGroup = groups.FirstOrDefault(g => g.Key != threeGroup.Key && g.Count() >= 2);
        if (pairGroup == null) return false;

        result = threeGroup.Take(3).Concat(pairGroup.Take(2)).ToList();
        return true;
    }

    private class Grouping<TKey, TElement> : IGrouping<TKey, TElement>
    {
        private readonly TKey key;
        private readonly IEnumerable<TElement> items;

        public Grouping(TKey key, IEnumerable<TElement> items)
        {
            this.key = key;
            this.items = items;
        }

        public TKey Key => key;
        public IEnumerator<TElement> GetEnumerator() => items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
