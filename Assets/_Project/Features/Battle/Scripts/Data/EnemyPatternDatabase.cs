using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(menuName = "CardBattle/EnemyPatternDatabase", fileName = "EnemyPatternDatabase")]
public class EnemyPatternDatabase : SerializedScriptableObject
{
    [Serializable]
    public class EnemyPatternEntry
    {
        [HorizontalGroup("Header", Width = 0.7f)]
        [LabelWidth(90)]
        public string patternName = "Attaque simple";

        [HorizontalGroup("Header")]
        [LabelWidth(65)]
        [MinValue(0)]
        [SuffixLabel("DMG", Overlay = true)]
        public int damage = 5;

        [LabelWidth(90)]
        public Schematic schematic;

        [FoldoutGroup("Détails", Expanded = false)]
        [TextArea(2, 4)]
        [HideLabel]
        public string description;
    }

    [Title("Configuration globale")]
    [PropertyRange(0.5f, 120f)]
    [SuffixLabel("sec", Overlay = true)]
    [InfoBox("Intervalle de base entre deux actions de l'ennemi.", InfoMessageType.None)]
    public float attackInterval = 20f;

    [Title("Patterns")]
    [ListDrawerSettings(
        ShowIndexLabels = true,
        DraggableItems = true,
        DefaultExpandedState = true,
        NumberOfItemsPerPage = 10)]
    [ValidateInput(nameof(HasValidPatterns), "Ajoute au moins un pattern valide.", InfoMessageType.Warning)]
    public List<EnemyPatternEntry> patterns = new();

    [PropertySpace(10)]
    [Button("Remplir le pattern par défaut", ButtonSizes.Medium)]
    [GUIColor(0.4f, 0.8f, 1f)]
    private void PopulateDefaults()
    {
        attackInterval = 20f;
        patterns = new List<EnemyPatternEntry>
        {
            new() { patternName = "Attaque simple", damage = 5 }
        };

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    [Button("Trier par dégâts", ButtonSizes.Small)]
    [EnableIf(nameof(HasMultiplePatterns))]
    private void SortByDamage()
    {
        patterns.Sort((a, b) => a.damage.CompareTo(b.damage));
#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    public EnemyPatternEntry GetPattern(int index)
    {
        if (patterns == null || patterns.Count == 0)
            return null;

        int safeIndex = ((index % patterns.Count) + patterns.Count) % patterns.Count;
        return patterns[safeIndex];
    }

    private bool HasValidPatterns() => patterns != null && patterns.Count > 0;
    private bool HasMultiplePatterns() => patterns != null && patterns.Count > 1;

#if UNITY_EDITOR
    [Title("Aperçu rapide")]
    [ShowInInspector, ReadOnly]
    private int PatternCount => patterns?.Count ?? 0;

    [ShowInInspector, ReadOnly]
    private float AverageDamage
    {
        get
        {
            if (patterns == null || patterns.Count == 0) return 0f;
            float sum = 0f;
            foreach (var p in patterns)
                if (p != null) sum += p.damage;
            return sum / patterns.Count;
        }
    }
#endif
}