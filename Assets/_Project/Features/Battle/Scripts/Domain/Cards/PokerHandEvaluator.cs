using System.Collections.Generic;
using System.Linq;

public sealed class PokerHandEvaluator
{
    public PokerComboType Evaluate(List<Card> selection)
    {
        if (selection == null || selection.Count == 0)
            return PokerComboType.Invalid;

        List<int> rankGroupSizes = selection
            .GroupBy(c => c.Rank)
            .Select(g => g.Count())
            .OrderByDescending(count => count)
            .ToList();

        bool allSameSuit = selection.All(c => c.Suit == selection[0].Suit);
        bool isSequential = selection.Count == 5 && IsSequential(selection);

        // Combinaisons de 5 cartes
        if (selection.Count == 5)
        {
            if (isSequential && allSameSuit) return PokerComboType.StraightFlush;
            if (rankGroupSizes[0] == 4) return PokerComboType.FourOfAKind;
            if (rankGroupSizes[0] == 3 && rankGroupSizes.Count > 1 && rankGroupSizes[1] == 2)
                return PokerComboType.FullHouse;
            if (allSameSuit) return PokerComboType.Flush;
            if (isSequential) return PokerComboType.Straight;
        }

        // Combinaisons possibles sur une sélection de 2 à 5 cartes
        if (rankGroupSizes[0] == 4) return PokerComboType.FourOfAKind;
        if (rankGroupSizes[0] == 3) return PokerComboType.ThreeOfAKind;
        if (rankGroupSizes.Count >= 2 && rankGroupSizes[0] == 2 && rankGroupSizes[1] == 2)
            return PokerComboType.TwoPair;
        if (rankGroupSizes[0] == 2) return PokerComboType.Pair;

        // Aucune combinaison formée = Carte haute
        return PokerComboType.HighCard;
    }

    private bool IsSequential(List<Card> selection)
    {
        var orderedRanks = selection
            .Select(c => (int)c.Rank)
            .Distinct()
            .OrderBy(r => r)
            .ToList();

        if (orderedRanks.Count != selection.Count) return false;

        // Cas particulier : la quinte basse A-2-3-4-5 (2, 3, 4, 5, 14)
        if (orderedRanks.Count == 5 &&
            orderedRanks[0] == 2 &&
            orderedRanks[1] == 3 &&
            orderedRanks[2] == 4 &&
            orderedRanks[3] == 5 &&
            orderedRanks[4] == (int)Rank.Ace)
        {
            return true;
        }

        // Cas classique (incluant 10-J-Q-K-A)
        for (int i = 1; i < orderedRanks.Count; i++)
        {
            if (orderedRanks[i] != orderedRanks[i - 1] + 1)
                return false;
        }

        return true;
    }
}
