using System.Collections.Generic;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ComboBar : VisualElement
{
    private const string ActiveClass = "combo-bar__item--active";

    private static readonly (PokerComboType Combo, string DefaultLabel)[] DefaultHands =
    {
        (PokerComboType.HighCard, "Carte haute"),
        (PokerComboType.Pair, "Paire"),
        (PokerComboType.TwoPair, "Double paire"),
        (PokerComboType.ThreeOfAKind, "Brelan"),
        (PokerComboType.Straight, "Suite"),
        (PokerComboType.Flush, "Couleur"),
        (PokerComboType.FullHouse, "Full"),
        (PokerComboType.FourOfAKind, "Carré"),
        (PokerComboType.StraightFlush, "Quinte flush"),
    };

    private readonly Dictionary<PokerComboType, Label> _comboLabels = new();

    public ComboBar()
    {
        AddToClassList("combo-bar");
        // Empêche la barre (et chacun de ses enfants) de bloquer les clics sur le bas des cartes
        pickingMode = PickingMode.Ignore;

        BuildItems(null);
    }

    // Permet d'afficher exactement les noms configurés dans PokerHandDatabase
    public void Setup(PokerHandDatabase handDatabase)
    {
        BuildItems(handDatabase);
        SetActiveCombo(PokerComboType.Invalid);
    }

    public void SetActiveCombo(PokerComboType activeCombo)
    {
        foreach (var pair in _comboLabels)
        {
            pair.Value.EnableInClassList(ActiveClass, pair.Key == activeCombo);
        }
    }

    private void BuildItems(PokerHandDatabase handDatabase)
    {
        Clear();
        _comboLabels.Clear();

        for (int i = 0; i < DefaultHands.Length; i++)
        {
            var (combo, defaultLabel) = DefaultHands[i];
            string text = defaultLabel;

            if (handDatabase != null)
            {
                var entry = handDatabase.GetEntry(combo);
                if (entry != null && !string.IsNullOrEmpty(entry.displayName))
                    text = entry.displayName;
            }

            var label = new Label(text);
            label.AddToClassList("combo-bar__item");
            label.pickingMode = PickingMode.Ignore;
            Add(label);
            _comboLabels[combo] = label;

            if (i < DefaultHands.Length - 1)
            {
                var separator = new Label("|");
                separator.AddToClassList("combo-bar__separator");
                separator.pickingMode = PickingMode.Ignore;
                Add(separator);
            }
        }
    }
}