using Core.Audio;
using Core.Dialogue;
using Core.Events;
using Core.GameFlow;
using Core.ServiceLocator;
using Features.Battle;
using Features.Pause;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UIElements;
using System.Collections.Generic;

public sealed class LevelManager : MonoBehaviour
{
    [TitleGroup("Level Data")]
    [Required, SerializeField, SceneObjectsOnly] private BattleLevelResolver _levelResolver;

    [TitleGroup("Level Data")]
    [Tooltip("Parent optionnel pour l'arène instanciée depuis LevelData.ArenaPrefab.")]
    [SerializeField, SceneObjectsOnly] private Transform _arenaParent;

    [TitleGroup("Audio")]
    [SerializeField, SceneObjectsOnly] private BattleAudioPresenter _battleAudioPresenter;

    [TitleGroup("UI & Databases")]
    [SerializeField] private UIDocument _uiDocument;
    [SerializeField, SceneObjectsOnly] private BattleResultController _resultScreen;
    [SerializeField, SceneObjectsOnly] private PauseScreenController _pauseScreen;
    [Required, SerializeField, AssetsOnly] private CardSpriteDatabase _spriteDatabase;
    [Required, SerializeField, AssetsOnly] private PokerHandDatabase _handDatabase;

    

    [BoxGroup("Combat Rules")]
    [HorizontalGroup("Combat Rules/Row", LabelWidth = 130)]
    [MinValue(1), SerializeField] private int _minHandSize = 8;

    [HorizontalGroup("Combat Rules/Row")]
    [MinValue(0f), SuffixLabel("s", overlay: true), SerializeField]
    private float _timeReductionPerHand = 5f;

    [HorizontalGroup("Combat Rules/DrawRow", LabelWidth = 130)]
    [MinValue(0f), SuffixLabel("s", overlay: true), SerializeField]
    private float _autoDrawInterval = 10f;

    [HorizontalGroup("Combat Rules/DrawRow")]
    [MinValue(1), SerializeField]
    private int _maxAutoDrawHandSize = 10;

    [TitleGroup("Scene & Timeline")]
    [FoldoutGroup("Scene & Timeline/Timeline", expanded: true)]
    [Required, SerializeField, SceneObjectsOnly] private PlayableDirector _playSkillDirector;

    [FoldoutGroup("Scene & Timeline/Timeline")]
    [Required, SerializeField, SceneObjectsOnly] private TimelineSignalBridge _signalBridge;

    [FoldoutGroup("Scene & Timeline/Battlers", expanded: true)]
    [Required, SerializeField, SceneObjectsOnly] private GameObject _playerObject;

    [FoldoutGroup("Scene & Timeline/Battlers")]
    [Required, SerializeField, SceneObjectsOnly] private GameObject _enemyObject;

    [FoldoutGroup("Scene & Timeline/Battlers")]
    [Required, SerializeField, SceneObjectsOnly] private GraffitiVFXPresenter _graffitiPresenter;

    [TitleGroup("Battler Stats (Fallback)")]
    [MinValue(1), SerializeField] private int _playerMaxHp = 30;
    [MinValue(1), SerializeField] private int _enemyMaxHp = 120;

    private DeckManager _deck;
    private CardSelection _cardSelection;
    private BattleManager _battleManager;
    private CombatSequenceRunner _sequenceRunner;
    private LevelData _currentLevel;
    private BattleState? _pendingResultState;

    private HandPresenter _handPresenter;
    private BattlerHud _playerHud;
    private BattlerHud _enemyHud;
    private DrawTimerHud _drawTimerHud;
    private EnemyTimerHud _enemyTimerHud;
    private BattlerAnimationPresenter _playerAnim;
    private BattlerAnimationPresenter _enemyAnim;
    private BattlePresenter _battlePresenter;
    private HandDescriptionPresenter _handDescriptionPresenter;
    private BattleDebugPresenter _debugPresenter;


    private GameObject _spawnedArenaInstance;
    private bool _isDialogueBlocking;

    private void Start() => Build();

    private void Update()
    {
        if (_pauseScreen != null && _pauseScreen.IsPaused)
            return;

        if (_isDialogueBlocking)
            return;

        _battleManager?.Tick(Time.deltaTime);
        _sequenceRunner?.Tick();

        if (_pendingResultState.HasValue && (_sequenceRunner == null || !_sequenceRunner.IsBusy))
        {
            BattleState finalState = _pendingResultState.Value;
            _pendingResultState = null;
            _pauseScreen?.SetCanPause(false);

            if (finalState == BattleState.Victory)
            {
                string victoryNode = _currentLevel != null ? _currentLevel.VictoryDialogueNode : null;
                TryPlayBattleDialogue(victoryNode, () => _resultScreen?.Show(true));
            }
            else
            {
                _resultScreen?.Show(false);
            }
        }
    }

    private void TryPlayBattleDialogue(string nodeName, System.Action onComplete)
    {
        if (string.IsNullOrWhiteSpace(nodeName) || !GameServiceLocator.IsAvailable<IDialogueService>())
        {
            onComplete?.Invoke();
            return;
        }

        IGameManager gameManager = GameServiceLocator.IsAvailable<IGameManager>() ? GameServiceLocator.Get<IGameManager>() : null;

        if (gameManager != null && gameManager.RunState.IsNodeCleared(gameManager.RunState.ActiveNodeId))
        {
            onComplete?.Invoke();
            return;
        }

        gameManager?.MarkDialogueSeen(nodeName);
        _isDialogueBlocking = true;

        GameServiceLocator.Get<IDialogueService>().PlayNode(nodeName, () =>
        {
            _isDialogueBlocking = false;
            onComplete?.Invoke();
        });
    }

    private void OnDestroy()
    {
        _sequenceRunner?.Dispose();
        _battlePresenter?.Dispose();
        _enemyTimerHud?.Dispose();
        _playerHud?.Dispose();
        _enemyHud?.Dispose();
        _playerAnim?.Dispose();
        _enemyAnim?.Dispose();
        _handPresenter?.Dispose();
        _handDescriptionPresenter?.Dispose();
        _debugPresenter?.Dispose();
        _drawTimerHud?.Dispose();
        _battleAudioPresenter?.Unbind();
        if(_graffitiPresenter != null)
            _graffitiPresenter?.Unbind();

        if (_battleManager != null)
        {
            _battleManager.OnStateChanged -= HandleBattleStateChanged;
            _battleManager.OnAutoCardsDrawn -= HandleAutoCardsDrawn;
        }
            

        if (_resultScreen != null)
        {
            _resultScreen.OnRetryClicked -= HandleRetryClicked;
            _resultScreen.OnContinueClicked -= HandleContinueClicked;
            _resultScreen.OnReturnToMapClicked -= HandleReturnToMapClicked;
        }

        if (_pauseScreen != null)
            _pauseScreen.OnPaused -= HandlePaused;

        if (_spawnedArenaInstance != null)
            Destroy(_spawnedArenaInstance);
    }

    private void Build()
    {
        LevelData level = _levelResolver != null
            ? (_levelResolver.CurrentLevel ?? _levelResolver.ResolveCurrentLevel())
            : null;

        if (level == null)
            Debug.LogError("[LevelManager] Aucun LevelData résolu — vérifie _levelResolver et son _debugFallbackLevel.");

        _currentLevel = level;

        if (_currentLevel != null && _currentLevel.MusicCue != null && GameServiceLocator.IsAvailable<IAudioService>())
            GameServiceLocator.Get<IAudioService>().PlayMusic(_currentLevel.MusicCue);

        _pendingResultState = null;
        _resultScreen?.Hide();

        if (_resultScreen != null)
        {
            _resultScreen.OnRetryClicked += HandleRetryClicked;
            _resultScreen.OnContinueClicked += HandleContinueClicked;
            _resultScreen.OnReturnToMapClicked += HandleReturnToMapClicked;
        }

        PlayerLevelConfig playerConfig = level != null ? level.Player : null;
        EnemySpawnConfig enemyConfig = level != null ? level.Enemy : null;

        // 0. Arène optionnelle
        if (level != null && level.ArenaPrefab != null)
            _spawnedArenaInstance = Instantiate(level.ArenaPrefab, _arenaParent);

        // 1. Résolution des stats et remplacement des enfants si un prefab est défini
        int playerMaxHp = playerConfig != null && playerConfig.MaxHp > 0
            ? playerConfig.MaxHp
            : _playerMaxHp;

        int enemyMaxHp = enemyConfig != null && enemyConfig.MaxHp > 0
            ? enemyConfig.MaxHp
            : _enemyMaxHp;

        int resolvedHandSize = playerConfig != null && playerConfig.StartingHandOverride > 0
            ? playerConfig.StartingHandOverride
            : _minHandSize;

        GameObject playerVisual = ResolveBattlerVisual(
            _playerObject,
            playerConfig != null ? playerConfig.Prefab : null,
            playerConfig != null ? playerConfig.SpawnOffset : Vector3.zero,
            playerConfig != null ? Quaternion.Euler(playerConfig.SpawnEulerAngles) : Quaternion.identity);

        GameObject enemyVisual = ResolveBattlerVisual(
            _enemyObject,
            enemyConfig != null ? enemyConfig.Prefab : null,
            enemyConfig != null ? enemyConfig.SpawnOffset : Vector3.zero,
            Quaternion.identity);

        // 2. Logique
        VisualElement root = _uiDocument.rootVisualElement;

        _deck = DeckManager.CreateStandard52Deck();
        _cardSelection = new CardSelection(_deck);
        PlayerBattler player = new PlayerBattler(playerMaxHp);
        AiBattler enemy = new AiBattler(enemyMaxHp);

        _battleManager = new BattleManager(
            player,
            enemy,
            _deck,
            _handDatabase,
            enemyConfig != null ? enemyConfig.AttackInterval : 20f,
            enemyConfig?.Patterns,
            resolvedHandSize,
            _timeReductionPerHand,
            _autoDrawInterval,
            _maxAutoDrawHandSize
        );

        _battleManager.OnStateChanged += HandleBattleStateChanged;
        _battleManager.OnAutoCardsDrawn += HandleAutoCardsDrawn;

        // Les ancres _playerObject / _enemyObject restent les racines côté CombatSequenceRunner
        _sequenceRunner = new CombatSequenceRunner(
            _battleManager,
            _playSkillDirector,
            _signalBridge,
            _playerObject,
            _enemyObject,
            _graffitiPresenter
        );

        // 3. Vues / Presenters
        ComboBar comboBar = root.Q<ComboBar>("combo-bar");
        comboBar?.Setup(_handDatabase);

        _handPresenter = new HandPresenter(root.Q<CardHandLayout>("hand-container"), _spriteDatabase);
        _handDescriptionPresenter = new HandDescriptionPresenter(_cardSelection, _handPresenter, _handDatabase, root.Q<VisualElement>("hand-desc-banner"), root.Q<Label>("hand-desc-label"));
        _playerHud = new BattlerHud(player, root.Q<HealthBar>("player-hp-bar"));
        _enemyHud = new BattlerHud(enemy, root.Q<HealthBar>("ai-hp-bar"));
        _enemyTimerHud = new EnemyTimerHud(_battleManager, root.Q<TimerBar>("ai-timer-bar"));

        Animator playerAnimator = playerVisual != null ? playerVisual.GetComponentInChildren<Animator>() : null;
        Animator enemyAnimator = enemyVisual != null ? enemyVisual.GetComponentInChildren<Animator>() : null;

        _playerAnim = new BattlerAnimationPresenter(player, playerAnimator);
        _enemyAnim = new BattlerAnimationPresenter(enemy, enemyAnimator);

        // 4. Branchement
        _battlePresenter = new BattlePresenter(_battleManager, _handPresenter, _cardSelection, comboBar);
        _battleAudioPresenter?.Bind(_battleManager, _cardSelection, _handPresenter, _signalBridge);
        _graffitiPresenter?.Bind(_signalBridge);
        _handPresenter.Refresh(_deck.DrawUpTo(resolvedHandSize));
        _drawTimerHud = new DrawTimerHud(_battleManager, root.Q<VisualElement>("draw-timer-bar"));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_pauseScreen != null)
        {
            UIDocument pauseDoc = _pauseScreen.GetComponent<UIDocument>();
            if (pauseDoc != null)
            {
                _debugPresenter = new BattleDebugPresenter(
                    pauseDoc.rootVisualElement,
                    _battleManager,
                    _deck,
                    _handPresenter,
                    () => _pauseScreen.Resume()); 
            }
        }

        _pauseScreen.OnPaused += HandlePaused;
#endif

        TryPlayBattleDialogue(_currentLevel != null ? _currentLevel.IntroDialogueNode : null, onComplete: null);
    }

    private void HandlePaused()
    {
        _debugPresenter?.Refresh();
    }

    private static GameObject ResolveBattlerVisual(
        GameObject anchor,
        GameObject prefabOverride,
        Vector3 localOffset,
        Quaternion localRotationOffset)
    {
        if (anchor == null)
            return null;

        if (prefabOverride == null)
        {
            anchor.transform.localPosition += localOffset;
            anchor.transform.localRotation *= localRotationOffset;
            return anchor;
        }

        Transform anchorTransform = anchor.transform;
        for (int i = anchorTransform.childCount - 1; i >= 0; i--)
        {
            GameObject oldChild = anchorTransform.GetChild(i).gameObject;
            oldChild.SetActive(false);
            oldChild.transform.SetParent(null); // évite que GetComponentInChildren récupère l'ancien Animator cette frame
            Destroy(oldChild);
        }

        GameObject instance = Instantiate(prefabOverride, anchorTransform, worldPositionStays: false);
        instance.transform.localPosition = localOffset;
        instance.transform.localRotation = localRotationOffset;
        return instance;
    }

    private void HandleBattleStateChanged(BattleState state)
    {
        if (state == BattleState.Fighting)
            return;

        _pendingResultState = state;
    }

    private void HandleRetryClicked()
    {
#if UNITY_EDITOR
        bool hasActiveEncounter = GameServiceLocator.IsAvailable<IGameManager>()
            && !string.IsNullOrEmpty(GameServiceLocator.Get<IGameManager>().RunState.ActiveEncounterId);

        if (!hasActiveEncounter && _currentLevel != null)
        {
            string assetPath = UnityEditor.AssetDatabase.GetAssetPath(_currentLevel);
            if (!string.IsNullOrEmpty(assetPath))
                UnityEditor.EditorPrefs.SetString(LevelData.DebugLevelAssetPathPrefKey, assetPath);
        }
#endif

        EventBus.Publish(new SceneTransitionRequestedEvent
        {
            SceneName = GameScenes.Battle,
            TransitionMode = SceneTransitionMode.Single
        });
    }

    private void HandleContinueClicked()
    {
        EventBus.Publish(new BattleFinishedEvent
        {
            PlayerWon = true,
            TransitionMode = _currentLevel != null ? _currentLevel.ExitTransitionMode : SceneTransitionMode.Default
        });
    }

    private void HandleReturnToMapClicked()
    {
        EventBus.Publish(new BattleFinishedEvent
        {
            PlayerWon = false,
            TransitionMode = _currentLevel != null ? _currentLevel.ExitTransitionMode : SceneTransitionMode.Default,
            OverrideDefeatBehavior = true,
            ReturnToTitleOnDefeat = false
        });
    }

    private void HandleAutoCardsDrawn(IReadOnlyList<Card> drawnCards)
    {
        _handPresenter?.AddCards(drawnCards);
    }

}