using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

[CreateAssetMenu(menuName = "CardBattle/PokerHandDatabase", fileName = "PokerHandDatabase")]
public class PokerHandDatabase : SerializedScriptableObject
{
    [Serializable]
    public class PokerHandEntry
    {
        [HorizontalGroup("Row", Width = 0.35f)]
        [HideLabel]
        public PokerComboType comboType;

        [HorizontalGroup("Row", Width = 0.42f)]
        [HideLabel, SuffixLabel("Nom", Overlay = true)]
        public string displayName;

        [HorizontalGroup("Row")]
        [HideLabel, MinValue(0), SuffixLabel("dmg", Overlay = true)]
        public int baseDamage;

        [LabelWidth(75)]
        public Schematic schematic;

        [LabelWidth(75), TextArea(1, 2)]
        [Tooltip("Balises disponibles : {dmg}, {name}")]
        public string description;

        public string GetFormattedDescription()
        {
            if (string.IsNullOrWhiteSpace(description))
                return string.Empty;

            return description
                .Replace("{dmg}", baseDamage.ToString())
                .Replace("{name}", string.IsNullOrWhiteSpace(displayName) ? comboType.ToString() : displayName);
        }
    }

    [InfoBox("Chaque PokerComboType doit être unique.", InfoMessageType.Error, nameof(HasDuplicateCombos))]
    [InfoBox("Il manque une ou plusieurs mains par rapport à l'enum PokerComboType.", InfoMessageType.Warning, nameof(HasMissingCombos))]
    [ListDrawerSettings(
        ShowIndexLabels = true,
        DraggableItems = true,
        DefaultExpandedState = true,
        NumberOfItemsPerPage = 9)]
    [Searchable]
    public List<PokerHandEntry> hands = new();

    private Dictionary<PokerComboType, PokerHandEntry> _cache;

    private void OnEnable()
    {
        RebuildCache();
    }

    public void RebuildCache()
    {
        _cache = new Dictionary<PokerComboType, PokerHandEntry>(hands.Count);
        foreach (var entry in hands)
        {
            if (entry == null) continue;
            _cache.TryAdd(entry.comboType, entry);
        }
    }

    public PokerHandEntry GetEntry(PokerComboType combo)
    {
        if (_cache == null)
            RebuildCache();

        if (_cache.TryGetValue(combo, out var entry))
            return entry;

        Debug.LogWarning($"PokerHandDatabase : aucune entrée pour {combo}", this);
        return null;
    }

    public int GetDamage(PokerComboType combo) => GetEntry(combo)?.baseDamage ?? 0;

    [PropertyOrder(-1)]
    [Button("Remplir les 9 mains", ButtonSizes.Large)]
    [GUIColor(0.35f, 0.8f, 0.45f)]
    private void PopulateDefaults()
    {
        hands = new List<PokerHandEntry>
        {
            new() { comboType = PokerComboType.HighCard,      displayName = "Carte haute",  baseDamage = 2 },
            new() { comboType = PokerComboType.Pair,          displayName = "Paire",        baseDamage = 5 },
            new() { comboType = PokerComboType.TwoPair,       displayName = "Double paire", baseDamage = 8 },
            new() { comboType = PokerComboType.ThreeOfAKind,  displayName = "Brelan",       baseDamage = 12 },
            new() { comboType = PokerComboType.Straight,      displayName = "Suite",        baseDamage = 16 },
            new() { comboType = PokerComboType.Flush,         displayName = "Couleur",      baseDamage = 20 },
            new() { comboType = PokerComboType.FullHouse,     displayName = "Full",         baseDamage = 25 },
            new() { comboType = PokerComboType.FourOfAKind,   displayName = "Carré",        baseDamage = 35 },
            new() { comboType = PokerComboType.StraightFlush, displayName = "Quinte flush", baseDamage = 50 },
        };

        RebuildCache();

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    [Button("Trier par combo"), PropertyOrder(-1)]
    private void SortByCombo()
    {
        hands.Sort((a, b) => a.comboType.CompareTo(b.comboType));
        RebuildCache();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

#if UNITY_EDITOR
    private bool HasDuplicateCombos()
    {
        var seen = new HashSet<PokerComboType>();
        foreach (var entry in hands)
        {
            if (entry != null && !seen.Add(entry.comboType))
                return true;
        }
        return false;
    }

    private bool HasMissingCombos()
    {
        var present = new HashSet<PokerComboType>();
        foreach (var entry in hands)
            if (entry != null) present.Add(entry.comboType);

        foreach (PokerComboType value in Enum.GetValues(typeof(PokerComboType)))
        {
            if (value == PokerComboType.Invalid) continue;
            if (!present.Contains(value)) return true;
        }

        return false;
    }
#endif


}