using Core.Events;
using Core.ServiceLocator;
using UnityEngine;
using UnityEngine.SceneManagement;
using Core.Save;

namespace Core.GameFlow
{
    public sealed class SceneFlow : MonoBehaviour,
        IEventListener<StartRunRequestedEvent>,
        IEventListener<ReturnToTitleRequestedEvent>,
        IEventListener<MapNodeSelectedEvent>,
        IEventListener<BattleFinishedEvent>,
        IEventListener<SceneTransitionRequestedEvent>,
        IEventListener<ContinueRunRequestedEvent>
    {
        [SerializeField] private string _bootstrapScene = GameScenes.Bootstrap;
        [SerializeField] private string _initialScene = GameScenes.TitleScreen;
        [SerializeField] private SceneTransitionMode _initialTransitionMode = SceneTransitionMode.Default;
        [SerializeField] private bool _returnToTitleOnDefeat = true;

        private static bool _hasActiveInstance;
        private bool _isOwner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _hasActiveInstance = false;

        private void Awake()
        {
            if (_hasActiveInstance)
            {
                Destroy(gameObject);
                return;
            }

            _hasActiveInstance = true;
            _isOwner = true;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            if (!_isOwner) return;

            this.EventStartListening<StartRunRequestedEvent>();
            this.EventStartListening<ReturnToTitleRequestedEvent>();
            this.EventStartListening<MapNodeSelectedEvent>();
            this.EventStartListening<BattleFinishedEvent>();
            this.EventStartListening<SceneTransitionRequestedEvent>();
            this.EventStartListening<ContinueRunRequestedEvent>();
        }

        private void Start()
        {
            if (!_isOwner) return;

            if (SceneManager.GetActiveScene().name == _bootstrapScene)
            {
                string targetScene = _initialScene;

#if UNITY_EDITOR
                const string prefKey = "UrbanColorist.PlayFromBootstrap.TargetScene";
                string overrideScene = UnityEditor.EditorPrefs.GetString(prefKey, string.Empty);
                if (!string.IsNullOrEmpty(overrideScene))
                {
                    UnityEditor.EditorPrefs.DeleteKey(prefKey);
                    targetScene = overrideScene;
                }
#endif

                LoadScene(targetScene, _initialTransitionMode);
            }
        }

        private void OnDisable()
        {
            if (!_isOwner) return;

            this.EventStopListening<StartRunRequestedEvent>();
            this.EventStopListening<ReturnToTitleRequestedEvent>();
            this.EventStopListening<MapNodeSelectedEvent>();
            this.EventStopListening<BattleFinishedEvent>();
            this.EventStopListening<SceneTransitionRequestedEvent>();
            this.EventStopListening<ContinueRunRequestedEvent>();
        }

        private void OnDestroy()
        {
            if (!_isOwner) return;

            _hasActiveInstance = false;
        }

        public void OnEvent(StartRunRequestedEvent e)
        {
            if (GameServiceLocator.IsAvailable<ISaveService>())
                GameServiceLocator.Get<ISaveService>().DeleteSave();

            if (TryGetGameManager(out var gameManager))
                gameManager.StartNewRun(e.RouteId);

            LoadScene(GameScenes.Map, e.TransitionMode);
        }

        public void OnEvent(ReturnToTitleRequestedEvent e)
        {
            if (TryGetGameManager(out var gameManager))
                gameManager.ResetRun();

            LoadScene(GameScenes.TitleScreen, e.TransitionMode);
        }

        public void OnEvent(MapNodeSelectedEvent e)
        {
            if (TryGetGameManager(out var gameManager))
                gameManager.BeginNode(e.NodeIndex, e.NodeId, e.EncounterId);

            LoadScene(GameScenes.Battle, e.TransitionMode);
        }

        public void OnEvent(BattleFinishedEvent e)
        {
            bool returnToTitleOnDefeat = e.OverrideDefeatBehavior
                ? e.ReturnToTitleOnDefeat
                : _returnToTitleOnDefeat;

            if (TryGetGameManager(out var gameManager))
            {
                gameManager.RecordBattleResult(e.PlayerWon);

                if (e.PlayerWon)
                {
                    gameManager.CompleteActiveNode();

                    if (GameServiceLocator.IsAvailable<ISaveService>())
                        GameServiceLocator.Get<ISaveService>().SaveProgress();

                    LoadScene(GameScenes.Map, e.TransitionMode);
                    return;
                }

                if (returnToTitleOnDefeat)
                {
                    gameManager.ResetRun();
                    LoadScene(GameScenes.TitleScreen, e.TransitionMode);
                    return;
                }

                LoadScene(GameScenes.Map, e.TransitionMode);
                return;
            }

            LoadScene(e.PlayerWon || !returnToTitleOnDefeat ? GameScenes.Map : GameScenes.TitleScreen, e.TransitionMode);
        }

        public void OnEvent(SceneTransitionRequestedEvent e)
        {
            LoadScene(e.SceneName, e.TransitionMode);
        }

        private static bool TryGetGameManager(out IGameManager gameManager)
        {
            if (GameServiceLocator.IsAvailable<IGameManager>())
            {
                gameManager = GameServiceLocator.Get<IGameManager>();
                return gameManager != null;
            }

            Debug.LogError("[SceneFlow] Aucun IGameManager enregistré dans GameServiceLocator.");
            gameManager = null;
            return false;
        }

        private static void LoadScene(string sceneName, SceneTransitionMode mode)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("[SceneFlow] Nom de scène vide.");
                return;
            }

            if (GameServiceLocator.IsAvailable<ISceneTransitionService>())
            {
                GameServiceLocator.Get<ISceneTransitionService>().LoadScene(sceneName, mode);
                return;
            }

            Debug.LogWarning($"[SceneFlow] Aucun ISceneTransitionService enregistré, fallback SceneManager.LoadScene(\"{sceneName}\").");
            SceneManager.LoadScene(sceneName);
        }

        public void OnEvent(ContinueRunRequestedEvent e)
        {
            bool loaded = GameServiceLocator.IsAvailable<ISaveService>()
                && GameServiceLocator.Get<ISaveService>().LoadProgress();

            if (!loaded)
            {
                Debug.LogWarning("[SceneFlow] Échec du chargement de la sauvegarde — nouvelle partie lancée.");
                if (TryGetGameManager(out var gameManager))
                    gameManager.StartNewRun(e.FallbackRouteId);
            }

            LoadScene(GameScenes.Map, e.TransitionMode);
        }
    }
}