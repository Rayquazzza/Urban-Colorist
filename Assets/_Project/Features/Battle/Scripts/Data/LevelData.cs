using Core.Audio;
using Core.GameFlow;
using Core.ServiceLocator;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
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
        [Tooltip("Prefab du joueur à instancier en enfant de _playerObject. Laisse vide pour garder les enfants existants de la scène.")]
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
    public sealed class EnemyPatternEntry
    {
        [HorizontalGroup("Header", Width = 0.7f)]
        [LabelWidth(90)]
        [SerializeField] private string _patternName = "Attaque simple";

        [HorizontalGroup("Header")]
        [LabelWidth(65)]
        [MinValue(0)]
        [SuffixLabel("DMG", Overlay = true)]
        [SerializeField] private int _damage = 5;

        [LabelWidth(90)]
        [SerializeField] private Schematic _schematic;

        [FoldoutGroup("Détails", Expanded = false)]
        [TextArea(2, 4)]
        [HideLabel]
        [SerializeField] private string _description;

        public string PatternName => _patternName;
        public int Damage => _damage;
        public Schematic Schematic => _schematic;
        public string Description => _description;

        public EnemyPatternEntry() { }

        public EnemyPatternEntry(string patternName, int damage, Schematic schematic = null, string description = null)
        {
            _patternName = patternName;
            _damage = damage;
            _schematic = schematic;
            _description = description;
        }
    }

    [Serializable]
    public sealed class EnemySpawnConfig
    {
        [HorizontalGroup("Header", Width = 72)]
        [HideLabel, PreviewField(68, ObjectFieldAlignment.Left), AssetsOnly]
        [Tooltip("Prefab de l'ennemi à instancier en enfant de _enemyObject. Laisse vide pour garder les enfants existants de la scène.")]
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

        [BoxGroup("Placement & Visuel")]
        [SerializeField] private Vector3 _spawnOffset;

        [BoxGroup("Placement & Visuel")]
        [PreviewField(50), AssetsOnly]
        [SerializeField] private Sprite _portrait;

        [BoxGroup("Patterns d'attaque")]
        [PropertyRange(0.5f, 120f)]
        [SuffixLabel("sec", Overlay = true)]
        [InfoBox("Intervalle de base entre deux actions de l'ennemi.", InfoMessageType.None)]
        [SerializeField] private float _attackInterval = 20f;

        [BoxGroup("Patterns d'attaque")]
        [ListDrawerSettings(
            ShowIndexLabels = true,
            DraggableItems = true,
            DefaultExpandedState = true,
            NumberOfItemsPerPage = 10)]
        [ValidateInput(nameof(HasValidPatterns), "Ajoute au moins un pattern valide.", InfoMessageType.Warning)]
        [SerializeField] private List<EnemyPatternEntry> _patterns = new List<EnemyPatternEntry>();

        public GameObject Prefab => _prefab;
        public string EnemyId => _enemyId;
        public string DisplayName => _displayName;
        public bool IsBoss => _isBoss;
        public int MaxHp => _maxHp;
        public Vector3 SpawnOffset => _spawnOffset;
        public Sprite Portrait => _portrait;

        public float AttackInterval => _attackInterval > 0f ? _attackInterval : 20f;
        public IReadOnlyList<EnemyPatternEntry> Patterns => _patterns;

        public EnemyPatternEntry GetPattern(int index)
        {
            if (_patterns == null || _patterns.Count == 0)
                return null;

            int safeIndex = ((index % _patterns.Count) + _patterns.Count) % _patterns.Count;
            return _patterns[safeIndex];
        }

        private bool HasValidPatterns() => _patterns != null && _patterns.Count > 0;

#if UNITY_EDITOR
        [BoxGroup("Patterns d'attaque/Aperçu rapide")]
        [ShowInInspector, ReadOnly]
        private int PatternCount => _patterns?.Count ?? 0;

        [BoxGroup("Patterns d'attaque/Aperçu rapide")]
        [ShowInInspector, ReadOnly]
        private float AverageDamage
        {
            get
            {
                if (_patterns == null || _patterns.Count == 0) return 0f;
                float sum = 0f;
                for (int i = 0; i < _patterns.Count; i++)
                {
                    if (_patterns[i] != null)
                        sum += _patterns[i].Damage;
                }
                return sum / _patterns.Count;
            }
        }

        public void EditorPopulateDefaultPattern()
        {
            _attackInterval = 20f;
            _patterns = new List<EnemyPatternEntry>
            {
                new EnemyPatternEntry("Attaque simple", 5)
            };
        }

        public void EditorSortPatternsByDamage()
        {
            _patterns?.Sort((a, b) => a.Damage.CompareTo(b.Damage));
        }

        public bool EditorHasMultiplePatterns => _patterns != null && _patterns.Count > 1;
#endif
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

        [TitleGroup("Dialogue")]
        [SerializeField] private string _introDialogueNode;
        [TitleGroup("Dialogue")]
        [SerializeField] private string _victoryDialogueNode;

        // ===================== ONGLET JOUEUR =====================

        [TabGroup("Tabs", "Joueur")]
        [HideLabel, InlineProperty]
        [SerializeField] private PlayerLevelConfig _player = new PlayerLevelConfig();

        // ===================== ONGLET ENNEMI =====================

        [TabGroup("Tabs", "Ennemi")]
        [HideLabel, InlineProperty]
        [SerializeField] private EnemySpawnConfig _enemy = new EnemySpawnConfig();

#if UNITY_EDITOR
        [TabGroup("Tabs", "Ennemi")]
        [HorizontalGroup("Tabs/Ennemi/PatternActions")]
        [Button("Remplir le pattern par défaut", ButtonSizes.Medium), GUIColor(0.4f, 0.8f, 1f)]
        private void PopulateDefaultEnemyPattern()
        {
            UnityEditor.Undo.RecordObject(this, "Remplir le pattern par défaut");
            _enemy.EditorPopulateDefaultPattern();
            UnityEditor.EditorUtility.SetDirty(this);
        }

        [TabGroup("Tabs", "Ennemi")]
        [HorizontalGroup("Tabs/Ennemi/PatternActions")]
        [Button("Trier par dégâts", ButtonSizes.Medium)]
        [EnableIf("@_enemy != null && _enemy.EditorHasMultiplePatterns")]
        private void SortEnemyPatternsByDamage()
        {
            UnityEditor.Undo.RecordObject(this, "Trier les patterns par dégâts");
            _enemy.EditorSortPatternsByDamage();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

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

        // ===================== PROPRIÉTÉS PUBLIQUES =====================

        public string EncounterId => string.IsNullOrWhiteSpace(_encounterId) ? name : _encounterId;
        public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;
        public LevelDifficulty Difficulty => _difficulty;
        public string Description => _description;
        public Sprite Thumbnail => _thumbnail;
        public GameObject ArenaPrefab => _arenaPrefab;
        public AudioCue MusicCue => _musicCue;

        public PlayerLevelConfig Player => _player;
        public EnemySpawnConfig Enemy => _enemy;

        public SceneTransitionMode ExitTransitionMode => _exitTransitionMode;
        public bool OverrideDefeatBehavior => _overrideDefeatBehavior;
        public bool ReturnToTitleOnDefeat => _returnToTitleOnDefeat;

        public string IntroDialogueNode => _introDialogueNode;
        public string VictoryDialogueNode => _victoryDialogueNode;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_encounterId))
                _encounterId = name;
        }

#if UNITY_EDITOR
        public const string DebugLevelAssetPathPrefKey = "UrbanColorist.Debug.LevelAssetPath";

        [PropertyOrder(-10)]
        [Button("▶ Tester ce niveau", ButtonSizes.Large)]
        [GUIColor(0.35f, 0.85f, 0.45f)]
        private void PlayThisLevel()
        {
            string assetPath = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogWarning("[LevelData] Sauvegarde l'asset avant de lancer le test.");
                return;
            }

            UnityEditor.EditorPrefs.SetString(DebugLevelAssetPathPrefKey, assetPath);

            if (UnityEditor.EditorApplication.isPlaying)
            {
                if (GameServiceLocator.IsAvailable<IGameManager>())
                    GameServiceLocator.Get<IGameManager>().BeginNode(-1, EncounterId, EncounterId);

                Core.Events.EventBus.Publish(new SceneTransitionRequestedEvent
                {
                    SceneName = GameScenes.Battle,
                    TransitionMode = SceneTransitionMode.Single
                });
                return;
            }

            UnityEditor.EditorPrefs.SetString("UrbanColorist.PlayFromBootstrap.TargetScene", GameScenes.Battle);
            UnityEditor.EditorApplication.isPlaying = true;
        }
#endif
    }
}