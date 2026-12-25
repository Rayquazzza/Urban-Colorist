using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UIElements;

public sealed class LevelManager : MonoBehaviour
{
    [SerializeField] private UIDocument _uiDocument;
    [SerializeField] private CardSpriteDatabase _spriteDatabase;
    [SerializeField] private PokerHandDatabase _handDatabase;
    [SerializeField] private EnemyPatternDatabase _enemyPatternDatabase;
    [SerializeField] private int _minHandSize = 8;
    [SerializeField] private float _timeReductionPerHand = 5f;
    [SerializeField] private PlayableDirector playSkillDirector;
    [SerializeField] private TimelineSignalBridge signalBridge;
    [SerializeField] private GameObject playerObject;
    [SerializeField] private GameObject enemyObject;

    private GameSession _session;
    private DeckManager _deck;
    private CardSelection _cardSelection;
    private BattleManager _battleManager;
    private CombatSequenceRunner _sequenceRunner;

    private HandPresenter _handPresenter;
    private BattlerHud _playerHud;
    private BattlerHud _enemyHud;
    private EnemyTimerHud _enemyTimerHud;
    private BattlePresenter _battlePresenter;

    private void Start()
    {
        Build();
    }

    private void Update()
    {
        _battleManager?.Tick(Time.deltaTime);
    }

    private void Build()
    {
        VisualElement root = _uiDocument.rootVisualElement;

        // 1. Logique
        _session = new GameSession();
        _deck = DeckManager.CreateStandard52Deck();
        _cardSelection = new CardSelection(_deck);
        PlayerBattler player = new PlayerBattler(30);
        AiBattler enemy = new AiBattler(120);
        _battleManager = new BattleManager(player, enemy, _deck, _handDatabase, _enemyPatternDatabase, _minHandSize, _timeReductionPerHand);
        _sequenceRunner = new CombatSequenceRunner( _battleManager, playSkillDirector, signalBridge, playerObject, enemyObject);

        // 2. Vues / Presenters
        ComboBar comboBar = root.Q<ComboBar>("combo-bar");
        comboBar?.Setup(_handDatabase);

        _handPresenter = new HandPresenter(root.Q<CardHandLayout>("hand-container"), _spriteDatabase);
        _playerHud = new BattlerHud(player, root.Q<HealthBar>("player-hp-bar"));
        _enemyHud = new BattlerHud(enemy, root.Q<HealthBar>("ai-hp-bar"));
        _enemyTimerHud = new EnemyTimerHud(_battleManager, root.Q<TimerBar>("ai-timer-bar"));

        // 3. Branchement
        _battlePresenter = new BattlePresenter(_battleManager, _handPresenter, _cardSelection, comboBar);

        _handPresenter.Refresh(_deck.DrawUpTo(_minHandSize));
    }
    private void OnDestroy()
    {
        _battlePresenter?.Dispose();
        _enemyTimerHud?.Dispose();
        _playerHud?.Dispose();
        _enemyHud?.Dispose();
    }
}