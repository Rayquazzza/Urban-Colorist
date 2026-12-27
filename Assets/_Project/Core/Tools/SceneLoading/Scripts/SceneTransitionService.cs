using Core.GameFlow;
using Core.ServiceLocator;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Tools
{
    public sealed class SceneTransitionService : MonoBehaviour, ISceneTransitionService
    {
        [Header("Mode par défaut")]
        [SerializeField] private SceneTransitionMode _defaultMode = SceneTransitionMode.Additive;

        [Header("Configuration Additive")]
        [SerializeField]
        private SceneLoadingSettings _additiveSettings = new SceneLoadingSettings
        {
            LoadingSceneName = GameScenes.AdditiveLoading,
            UnloadMethod = UnloadMethods.AllScenes,
            SecureLoad = true
        };

        [Header("Configuration Single")]
        [SerializeField] private string _singleLoadingSceneName = GameScenes.SingleLoading;
        [SerializeField] private bool _secureSingleLoad = true;

        private bool _isOwner;
        private bool _isTransitioning;
        private SceneTransitionMode _activeMode;
        private string _activeTargetSceneName;
        private string _activeLoadingSceneName;

        public bool IsTransitioning => _isTransitioning;

        public SceneTransitionMode DefaultMode
        {
            get => _defaultMode;
            set
            {
                if (value == SceneTransitionMode.Default)
                {
                    Debug.LogWarning("[SceneTransitionService] DefaultMode ne peut pas être 'Default'. Valeur ignorée.");
                    return;
                }
                _defaultMode = value;
            }
        }

        private void OnValidate()
        {
            if (_defaultMode == SceneTransitionMode.Default)
                _defaultMode = SceneTransitionMode.Additive;
        }

        private void Awake()
        {
            if (GameServiceLocator.IsAvailable<ISceneTransitionService>())
            {
                Destroy(gameObject);
                return;
            }

            _isOwner = true;
            DontDestroyOnLoad(gameObject);

            if (_defaultMode == SceneTransitionMode.Default)
                _defaultMode = SceneTransitionMode.Additive;

            GameServiceLocator.Register<ISceneTransitionService>(
                this,
                GameServiceLocator.ServiceLifecycle.Persistent,
                debugName: nameof(SceneTransitionService));

            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDestroy()
        {
            if (!_isOwner) return;

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            GameServiceLocator.Unregister<ISceneTransitionService>();
        }

        public void LoadScene(string sceneName, SceneTransitionMode mode = SceneTransitionMode.Default)
        {
            if (_isTransitioning)
            {
                Debug.LogWarning($"[SceneTransitionService] Transition déjà en cours, '{sceneName}' ignoré.");
                return;
            }

            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[SceneTransitionService] Nom de scène vide.");
                return;
            }

            SceneTransitionMode resolvedMode = mode == SceneTransitionMode.Default ? _defaultMode : mode;

            if (resolvedMode == SceneTransitionMode.Single)
                StartSingleTransition(sceneName);
            else
                StartAdditiveTransition(sceneName);
        }

        private void StartAdditiveTransition(string sceneName)
        {
            if (_additiveSettings == null)
                _additiveSettings = new SceneLoadingSettings { LoadingSceneName = GameScenes.AdditiveLoading };

            if (_additiveSettings.SecureLoad)
            {
                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    Debug.LogError($"[SceneTransitionService] '{sceneName}' n'est pas dans les Build Settings.");
                    return;
                }

                if (!Application.CanStreamedLevelBeLoaded(_additiveSettings.LoadingSceneName))
                {
                    Debug.LogError($"[SceneTransitionService] '{_additiveSettings.LoadingSceneName}' n'est pas dans les Build Settings.");
                    return;
                }
            }

            _isTransitioning = true;
            _activeMode = SceneTransitionMode.Additive;
            _activeTargetSceneName = System.IO.Path.GetFileNameWithoutExtension(sceneName);
            _activeLoadingSceneName = System.IO.Path.GetFileNameWithoutExtension(_additiveSettings.LoadingSceneName);

            AdditiveSceneLoader.LoadScene(sceneName, _additiveSettings);
        }

        private void StartSingleTransition(string sceneName)
        {
            if (_secureSingleLoad)
            {
                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    Debug.LogError($"[SceneTransitionService] '{sceneName}' n'est pas dans les Build Settings.");
                    return;
                }

                if (!Application.CanStreamedLevelBeLoaded(_singleLoadingSceneName))
                {
                    Debug.LogError($"[SceneTransitionService] '{_singleLoadingSceneName}' n'est pas dans les Build Settings.");
                    return;
                }
            }

            _isTransitioning = true;
            _activeMode = SceneTransitionMode.Single;
            _activeTargetSceneName = System.IO.Path.GetFileNameWithoutExtension(sceneName);
            _activeLoadingSceneName = System.IO.Path.GetFileNameWithoutExtension(_singleLoadingSceneName);

            SingleSceneLoader.LoadScene(sceneName, _singleLoadingSceneName);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_isTransitioning || _activeMode != SceneTransitionMode.Single) return;

            if (scene.name == _activeTargetSceneName)
                ResetTransitionState();
        }

        private void OnSceneUnloaded(Scene scene)
        {
            if (!_isTransitioning || _activeMode != SceneTransitionMode.Additive) return;

            if (scene.name == _activeLoadingSceneName)
                ResetTransitionState();
        }

        private void ResetTransitionState()
        {
            _isTransitioning = false;
            _activeMode = SceneTransitionMode.Default;
            _activeTargetSceneName = null;
            _activeLoadingSceneName = null;
        }
    }
}