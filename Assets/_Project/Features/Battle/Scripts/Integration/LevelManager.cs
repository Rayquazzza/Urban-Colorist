using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UIElements;

public sealed class LevelManager : MonoBehaviour
{
    [TitleGroup("UI & Databases")]
    [SerializeField] private UIDocument _uiDocument;
    [Required, SerializeField, AssetsOnly] private CardSpriteDatabase _spriteDatabase;
    [Required, SerializeField, AssetsOnly] private PokerHandDatabase _handDatabase;
    [Required, SerializeField, AssetsOnly] private EnemyPatternDatabase _enemyPatternDatabase;

    [BoxGroup("Combat Rules")]
    [HorizontalGroup("Combat Rules/Row", LabelWidth = 130)]
    [MinValue(1), SerializeField] private int _minHandSize = 8;

    [HorizontalGroup("Combat Rules/Row")]
    [MinValue(0f), SuffixLabel("s", overlay: true), SerializeField]
    private float _timeReductionPerHand = 5f;

    [TitleGroup("Scene & Timeline")]
    [FoldoutGroup("Scene & Timeline/Timeline", expanded: true)]
    [Required, SerializeField, SceneObjectsOnly] private PlayableDirector _playSkillDirector;

    [FoldoutGroup("Scene & Timeline/Timeline")]
    [Required, SerializeField, SceneObjectsOnly] private TimelineSignalBridge _signalBridge;

    [FoldoutGroup("Scene & Timeline/Battlers", expanded: true)]
    [Required, SerializeField, SceneObjectsOnly] private GameObject _playerObject;

    [FoldoutGroup("Scene & Timeline/Battlers")]
    [Required, SerializeField, SceneObjectsOnly] private GameObject _enemyObject;

    [TitleGroup("Battler Stats")]
    [MinValue(1), SerializeField] private int _playerMaxHp = 30;
    [MinValue(1), SerializeField] private int _enemyMaxHp = 120;

    private DeckManager _deck;
    private CardSelection _cardSelection;
    private BattleManager _battleManager;
    private CombatSequenceRunner _sequenceRunner;

    private HandPresenter _handPresenter;
    private BattlerHud _playerHud;
    private BattlerHud _enemyHud;
    private EnemyTimerHud _enemyTimerHud;
    private BattlerAnimationPresenter _playerAnim;
    private BattlerAnimationPresenter _enemyAnim;
    private BattlePresenter _battlePresenter;

    private void Start() => Build();

    private void Update()
    {
        _battleManager?.Tick(Time.deltaTime);
        _sequenceRunner?.Tick();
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
    }

    private void Build()
    {
        VisualElement root = _uiDocument.rootVisualElement;

        // 1. Logique
        _deck = DeckManager.CreateStandard52Deck();
        _cardSelection = new CardSelection(_deck);
        PlayerBattler player = new PlayerBattler(_playerMaxHp);
        AiBattler enemy = new AiBattler(_enemyMaxHp);

        _battleManager = new BattleManager(
            player,
            enemy,
            _deck,
            _handDatabase,
            _enemyPatternDatabase,
            _minHandSize,
            _timeReductionPerHand
        );

        _sequenceRunner = new CombatSequenceRunner(
            _battleManager,
            _playSkillDirector,
            _signalBridge,
            _playerObject,
            _enemyObject
        );

        // 2. Vues / Presenters
        ComboBar comboBar = root.Q<ComboBar>("combo-bar");
        comboBar?.Setup(_handDatabase);

        _handPresenter = new HandPresenter(root.Q<CardHandLayout>("hand-container"), _spriteDatabase);
        _playerHud = new BattlerHud(player, root.Q<HealthBar>("player-hp-bar"));
        _enemyHud = new BattlerHud(enemy, root.Q<HealthBar>("ai-hp-bar"));
        _enemyTimerHud = new EnemyTimerHud(_battleManager, root.Q<TimerBar>("ai-timer-bar"));
        _playerAnim = new BattlerAnimationPresenter(player, _playerObject.GetComponentInChildren<Animator>());
        _enemyAnim = new BattlerAnimationPresenter(enemy, _enemyObject.GetComponentInChildren<Animator>());

        // 3. Branchement
        _battlePresenter = new BattlePresenter(_battleManager, _handPresenter, _cardSelection, comboBar);
        _handPresenter.Refresh(_deck.DrawUpTo(_minHandSize));
    }
}

//#if UNITY_EDITOR
//    [TitleGroup("Debug")]
//    [Button(ButtonSizes.Medium), GUIColor(0.4f, 0.85f, 1f)]
//    [ShowIf("@UnityEngine.Application.isPlaying")]
//    private void ForceDrawHand()
//    {
//        if (_deck == null || _handPresenter == null) return;
//        _handPresenter.Refresh(_deck.DrawUpTo(_minHandSize));
//    }

//    [Button, EnableIf("@UnityEngine.Application.isPlaying && _battleManager != null")]
//    private void ResetBattleTimer() => _battleManager.Tick(0f); // à remplacer par ta vraie méthode de reset si elle existe
//#endif
//}