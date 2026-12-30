using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Tools;

namespace Core.Tools
{
    /// <summary>
    /// Version classique (mode Single) : la scÃ¨ne de chargement REMPLACE la scÃ¨ne d'origine,
    /// puis la destination remplace la scÃ¨ne de chargement.
    /// Ã€ placer dans la scÃ¨ne de chargement avec un Fader (ou DirectionalFader) dont "Forced Init State" est sur Active
    /// (on arrive sur un Ã©cran couvert, puis on le dÃ©couvre).
    ///
    /// Astuce : pour cacher la coupure A > chargement, couvre l'Ã©cran dans A avant d'appeler LoadScene.
    ///
    /// SÃ©quence :
    /// reveal initial > charge en Single (activation bloquÃ©e) > barre de progression
    /// > animation "terminÃ©" > delay > [hold] > cover > activation de la nouvelle scÃ¨ne
    /// </summary>
    public class SingleSceneLoader : MonoBehaviour
    {
        const float AsyncProgressLimit = 0.9f;

        [Header("Binding")]
        [Tooltip("Doit correspondre Ã  l'ID du Fader ou du DirectionalFader")]
        public int FaderID = 500;

        [Header("UI")]
        public CanvasGroup LoadingProgressBar;
        public CanvasGroup LoadingAnimation;
        public CanvasGroup LoadingCompleteAnimation;
        [Tooltip("DurÃ©e du fondu entre barre/animation et animation 'terminÃ©'")]
        public float UIFadeDuration = 0.1f;

        [Header("Time")]
        public float StartFadeDuration = 0.2f;
        public Ease StartFadeEase = Ease.OutCubic;
        public float ExitFadeDuration = 0.2f;
        public Ease ExitFadeEase = Ease.OutCubic;
        [Tooltip("DÃ©lai avant de quitter la scÃ¨ne une fois le chargement terminÃ©")]
        public float LoadCompleteDelay = 0.5f;
        public float ProgressBarSpeed = 2f;
        public bool InterpolateProgress = true;

        [Header("Events")]
        public ProgressEvent OnRealtimeProgress;
        public ProgressEvent OnInterpolatedProgress;
        public UnityEvent OnLoadStarted;
        public UnityEvent OnLoadProgressComplete;
        public UnityEvent OnInterpolatedLoadProgressComplete;
        public UnityEvent OnLoadComplete;

        static string _sceneToLoad = "";

        float _loadProgress;
        float _interpolatedProgress;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _sceneToLoad = "";

        /// <summary>Appelle Ã§a depuis n'importe quelle scÃ¨ne.</summary>
        public static void LoadScene(string sceneToLoad, string loadingSceneName = "LoadingScreen")
        {
            _sceneToLoad = sceneToLoad;
            Application.backgroundLoadingPriority = ThreadPriority.High;
            SceneManager.LoadScene(loadingSceneName); // mode Single : coupure sÃ¨che vers la scÃ¨ne de chargement
        }

        void Awake() => Time.timeScale = 1f;

        void Start()
        {
            SetGroup(LoadingProgressBar, 1f);
            SetGroup(LoadingAnimation, 1f);
            SetGroup(LoadingCompleteAnimation, 0f);

            if (!string.IsNullOrEmpty(_sceneToLoad)) StartCoroutine(LoadAsynchronously());
        }

        void Update()
        {
            OnRealtimeProgress?.Invoke(_loadProgress);

            _interpolatedProgress = InterpolateProgress
                ? Mathf.MoveTowards(_interpolatedProgress, _loadProgress, Time.unscaledDeltaTime * ProgressBarSpeed)
                : _loadProgress;
            OnInterpolatedProgress?.Invoke(_interpolatedProgress);
        }

        IEnumerator LoadAsynchronously()
        {
            Notify(LoadingStatus.LoadStarted, OnLoadStarted);

            // on dÃ©couvre l'Ã©cran (le panneau part)
            yield return null;
            FadeOutEvent.Trigger(StartFadeDuration, StartFadeEase, FaderID, true);
            yield return new WaitForSecondsRealtime(StartFadeDuration);

            // chargement sans activation
            AsyncOperation op = SceneManager.LoadSceneAsync(_sceneToLoad, LoadSceneMode.Single);
            op.allowSceneActivation = false;

            while (op.progress < AsyncProgressLimit)
            {
                _loadProgress = Mathf.Clamp01(op.progress / AsyncProgressLimit);
                yield return null;
            }

            _loadProgress = 1f;
            Notify(LoadingStatus.LoadProgressComplete, OnLoadProgressComplete);

            while (_interpolatedProgress < 1f) yield return null;
            Notify(LoadingStatus.InterpolatedLoadProgressComplete, OnInterpolatedLoadProgressComplete);

            // barre/animation -> animation "terminÃ©"
            ShowCompleteAnimation();
            yield return new WaitForSecondsRealtime(LoadCompleteDelay);

            while (SceneLoadingHolds.IsHeld(HoldPoint.BeforeSceneActivation)) yield return null;

            // on recouvre l'Ã©cran puis on active la nouvelle scÃ¨ne
            Notify(LoadingStatus.ExitFade, null);
            FadeInEvent.Trigger(ExitFadeDuration, ExitFadeEase, FaderID, true);
            yield return new WaitForSecondsRealtime(ExitFadeDuration);

            op.allowSceneActivation = true;
            Notify(LoadingStatus.LoadTransitionComplete, OnLoadComplete);
        }

        void ShowCompleteAnimation()
        {
            FadeGroup(LoadingProgressBar, 0f);
            FadeGroup(LoadingAnimation, 0f);
            if (LoadingCompleteAnimation != null) LoadingCompleteAnimation.gameObject.SetActive(true);
            FadeGroup(LoadingCompleteAnimation, 1f);
        }

        void FadeGroup(CanvasGroup group, float alpha)
        {
            if (group == null) return;
            group.DOFade(alpha, UIFadeDuration).SetUpdate(true);
        }

        static void SetGroup(CanvasGroup group, float alpha)
        {
            if (group != null) group.alpha = alpha;
        }

        void Notify(LoadingStatus status, UnityEvent unityEvent)
        {
            SceneLoadingEvents.RaiseStatus(_sceneToLoad, status);
            unityEvent?.Invoke();
        }
    }
}