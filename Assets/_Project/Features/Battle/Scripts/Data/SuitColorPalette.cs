using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "CardBattle/Suit Color Palette", fileName = "SuitColorPalette")]
public sealed class SuitColorPalette : ScriptableObject
{
    [SerializeField] private Color _clubsColor = new Color(1f, 0.85f, 0.15f, 1f);    // Jaune
    [SerializeField] private Color _diamondsColor = new Color(0.68f, 0.3f, 0.95f, 1f); // Violet
    [SerializeField] private Color _heartsColor = new Color(0.95f, 0.2f, 0.3f, 1f);    // Rouge
    [SerializeField] private Color _spadesColor = new Color(0.2f, 0.55f, 1f, 1f);      // Bleu

    public Color GetColor(Suit suit) => suit switch
    {
        Suit.Clubs => _clubsColor,
        Suit.Diamonds => _diamondsColor,
        Suit.Hearts => _heartsColor,
        Suit.Spades => _spadesColor,
        _ => Color.white
    };

    public List<Color> ResolveColors(IReadOnlyList<Card> cards)
    {
        var colors = new List<Color>(cards != null ? cards.Count : 0);
        if (cards == null)
            return colors;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null)
                colors.Add(GetColor(cards[i].Suit));
        }

        return colors;
    }
}