using System;
using System.Collections.Generic;
using Core.Audio;
using Core.GameFlow;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Features.Battle
{
    public enum LevelDifficulty
    {
        Easy,
        Normal,
        Hard,
        Boss
    }

    [Serializable]
    public sealed class PlayerLevelConfig
    {
        [HorizontalGroup("Top", Width = 84)]
        [HideLabel, PreviewField(80, ObjectFieldAlignment.Left), AssetsOnly]
        [Required("Un prefab joueur est requis.")]
        [SerializeField] private GameObject _prefab;

        [HorizontalGroup("Top")]
        [VerticalGroup("Top/Stats")]
        [MinValue(1)]
        [SerializeField] private int _maxHp = 100;

        [VerticalGroup("Top/Stats")]
        [Tooltip("Bonus/override facultatif pour le nombre de cartes en main de départ (0 = valeur par défaut du système de combat).")]
        [MinValue(0)]
        [SerializeField] private int _startingHandOverride;

        [BoxGroup("Positionnement")]
        [SerializeField] private Vector3 _spawnOffset;

        [BoxGroup("Positionnement")]
        [SerializeField] private Vector3 _spawnEulerAngles;

        public GameObject Prefab => _prefab;
        public int MaxHp => _maxHp;
        public int StartingHandOverride => _startingHandOverride;
        public Vector3 SpawnOffset => _spawnOffset;
        public Vector3 SpawnEulerAngles => _spawnEulerAngles;
    }

    [Serializable]
    public sealed class EnemySpawnConfig
    {
        [HorizontalGroup("Header", Width = 72)]
        [HideLabel, PreviewField(68, ObjectFieldAlignment.Left), AssetsOnly]
        [Required("Un prefab ennemi est requis.")]
        [SerializeField] private GameObject _prefab;

        [HorizontalGroup("Header")]
        [VerticalGroup("Header/Info")]
        [SerializeField] private string _enemyId = "enemy_default";

        [VerticalGroup("Header/Info")]
        [SerializeField] private string _displayName = "Ennemi";

        [VerticalGroup("Header/Info")]
        [SerializeField] private bool _isBoss;

        [BoxGroup("Stats")]
        [MinValue(1)]
        [SerializeField] private int _maxHp = 80;

        [BoxGroup("Stats")]
        [MinValue(0)]
        [SerializeField] private int _baseDamage = 10;

        [BoxGroup("Placement & Visuel")]
        [MinValue(0)]
        [SerializeField] private int _spawnSlotIndex;

        [BoxGroup("Placement & Visuel")]
        [SerializeField] private Vector3 _spawnOffset;

        [BoxGroup("Placement & Visuel")]
        [PreviewField(50), AssetsOnly]
        [SerializeField] private Sprite _portrait;

        public string DisplayLabel => $"{(_isBoss ? "[BOSS] " : string.Empty)}{_displayName} ({_maxHp} PV)";

        public GameObject Prefab => _prefab;
        public string EnemyId => _enemyId;
        public string DisplayName => _displayName;
        public bool IsBoss => _isBoss;
        public int MaxHp => _maxHp;
        public int BaseDamage => _baseDamage;
        public int SpawnSlotIndex => _spawnSlotIndex;
        public Vector3 SpawnOffset => _spawnOffset;
        public Sprite Portrait => _portrait;
    }

    [CreateAssetMenu(menuName = "Urban Colorist/Battle/Level Data", fileName = "Level_New")]
    public sealed class LevelData : ScriptableObject
    {
        // ===================== ONGLET GÉNÉRAL =====================

        [TabGroup("Tabs", "Général")]
        [HorizontalGroup("Tabs/Général/Identity", Width = 84)]
        [HideLabel, PreviewField(80, ObjectFieldAlignment.Left), AssetsOnly]
        [SerializeField] private Sprite _thumbnail;

        [TabGroup("Tabs", "Général")]
        [HorizontalGroup("Tabs/Général/Identity")]
        [VerticalGroup("Tabs/Général/Identity/Fields")]
        [Required("L'EncounterId doit correspondre au champ _encounterId d'un MapNodeData.")]
        [SerializeField] private string _encounterId;

        [VerticalGroup("Tabs/Général/Identity/Fields")]
        [SerializeField] private string _displayName;

        [VerticalGroup("Tabs/Général/Identity/Fields")]
        [SerializeField] private LevelDifficulty _difficulty = LevelDifficulty.Normal;

        [TabGroup("Tabs", "Général")]
        [TextArea(2, 4)]
        [SerializeField] private string _description;

        [TabGroup("Tabs", "Général")]
        [BoxGroup("Tabs/Général/Ambiance & Arène")]
        [AssetsOnly, Tooltip("Prefab d'environnement/arène à instancier (optionnel si déjà dans la scène).")]
        [SerializeField] private GameObject _arenaPrefab;

        [BoxGroup("Tabs/Général/Ambiance & Arène")]
        [Tooltip("Musique lancée via IAudioService.PlayMusic au chargement du niveau.")]
        [SerializeField] private AudioCue _musicCue;

        // ===================== ONGLET JOUEUR =====================

        [TabGroup("Tabs", "Joueur")]
        [HideLabel, InlineProperty]
        [SerializeField] private PlayerLevelConfig _player = new PlayerLevelConfig();

        // ===================== ONGLET ENNEMIS =====================

        [TabGroup("Tabs", "Ennemis")]
        [InfoBox("Ajoute un ou plusieurs ennemis pour ce combat. L'index de slot permet à ton spawner de les positionner.")]
        [ListDrawerSettings(
            ShowIndexLabels = true,
            ListElementLabelName = nameof(EnemySpawnConfig.DisplayLabel),
            DraggableItems = true)]
        [SerializeField] private List<EnemySpawnConfig> _enemies = new List<EnemySpawnConfig>();

        // ===================== ONGLET RÈGLES =====================

        [TabGroup("Tabs", "Règles")]
        [BoxGroup("Tabs/Règles/Transition & Flow")]
        [SerializeField] private SceneTransitionMode _exitTransitionMode = SceneTransitionMode.Default;

        [BoxGroup("Tabs/Règles/Transition & Flow")]
        [Tooltip("Active pour forcer une règle différente de SceneFlow._returnToTitleOnDefeat.")]
        [SerializeField] private bool _overrideDefeatBehavior;

        [BoxGroup("Tabs/Règles/Transition & Flow")]
        [ShowIf(nameof(_overrideDefeatBehavior))]
        [SerializeField] private bool _returnToTitleOnDefeat = true;

        [TabGroup("Tabs", "Règles")]
        [BoxGroup("Tabs/Règles/Récompenses (Placeholder)")]
        [MinValue(0)]
        [SerializeField] private int _currencyReward;

        [BoxGroup("Tabs/Règles/Récompenses (Placeholder)")]
        [SerializeField] private string _unlockTag;

        // ===================== PROPRIÉTÉS PUBLIQUES =====================

        public string EncounterId => string.IsNullOrWhiteSpace(_encounterId) ? name : _encounterId;
        public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;
        public LevelDifficulty Difficulty => _difficulty;
        public string Description => _description;
        public Sprite Thumbnail => _thumbnail;
        public GameObject ArenaPrefab => _arenaPrefab;
        public AudioCue MusicCue => _musicCue;

        public PlayerLevelConfig Player => _player;
        public IReadOnlyList<EnemySpawnConfig> Enemies => _enemies;

        public SceneTransitionMode ExitTransitionMode => _exitTransitionMode;
        public bool OverrideDefeatBehavior => _overrideDefeatBehavior;
        public bool ReturnToTitleOnDefeat => _returnToTitleOnDefeat;
        public int CurrencyReward => _currencyReward;
        public string UnlockTag => _unlockTag;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_encounterId))
                _encounterId = name;
        }
    }
}