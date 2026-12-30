using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

namespace Core.Tools
{
    [Serializable]
    public class ProgressEvent : UnityEvent<float> { }

    /// <summary>Ã‰tapes de la sÃ©quence de chargement (utilisÃ©es par l'event statique et les UnityEvents).</summary>
    public enum LoadingStatus
    {
        LoadStarted,
        BeforeEntryFade,
        EntryFade,
        AfterEntryFade,
        UnloadOriginScene,
        LoadDestinationScene,
        LoadProgressComplete,
        InterpolatedLoadProgressComplete,
        BeforeSceneActivation,
        DestinationSceneActivation,
        AfterSceneActivation,
        ExitFade,
        UnloadSceneLoader,
        LoadTransitionComplete
    }

    public enum UnloadMethods { None, ActiveScene, AllScenes }

    /// <summary>
    /// Points oÃ¹ la sÃ©quence peut Ãªtre mise en attente depuis l'extÃ©rieur (voir SceneLoadingHolds).
    /// </summary>
    public enum HoldPoint
    {
        AfterEntryCover,        // aprÃ¨s que l'Ã©cran soit couvert, avant de dÃ©charger l'ancienne scÃ¨ne
        AfterUnloadOrigin,      // aprÃ¨s le dÃ©chargement de l'ancienne scÃ¨ne, avant de charger la nouvelle
        BeforeSceneActivation,  // nouvelle scÃ¨ne chargÃ©e mais pas encore activÃ©e
        BeforeExitReveal        // nouvelle scÃ¨ne activÃ©e, Ã©cran encore couvert
    }

    [Serializable]
    public class SpeedInterval
    {
        [Range(0f, 1f)] public float From = 0f;
        [Range(0f, 1f)] public float To = 1f;
        public float Speed = 1f;
        public bool Contains(float t) => t >= From && t <= To;
    }

    /// <summary>Ã‰vÃ©nement statique Ã©mis Ã  chaque Ã©tape de la sÃ©quence (pour que d'autres scripts puissent rÃ©agir).</summary>
    public static class SceneLoadingEvents
    {
        public static event Action<string, LoadingStatus> StatusChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => StatusChanged = null;

        public static void RaiseStatus(string sceneName, LoadingStatus status) => StatusChanged?.Invoke(sceneName, status);
    }

    /// <summary>
    /// Permet Ã  n'importe quel script de bloquer la sÃ©quence Ã  un point prÃ©cis.
    /// Exemple : SceneLoadingHolds.Set(HoldPoint.BeforeSceneActivation, true); ... puis false quand ta sauvegarde est finie.
    /// </summary>
    public static class SceneLoadingHolds
    {
        static readonly Dictionary<HoldPoint, bool> _holds = new Dictionary<HoldPoint, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _holds.Clear();

        public static void Set(HoldPoint point, bool state) => _holds[point] = state;
        public static bool IsHeld(HoldPoint point) => _holds.TryGetValue(point, out bool v) && v;
        public static void ClearAll() => _holds.Clear();
    }

    /// <summary>RÃ©glages du chargement additif (dÃ©lais, durÃ©es, courbes DOTween...).</summary>
    [Serializable]
    public class SceneLoadingSettings
    {
        public string LoadingSceneName = "AdditiveLoadingScene";
        public ThreadPriority ThreadPriority = ThreadPriority.High;
        public UnloadMethods UnloadMethod = UnloadMethods.AllScenes;
        [Tooltip("VÃ©rifie que les scÃ¨nes sont dans le Build Settings avant de lancer")]
        public bool SecureLoad = true;

        [Header("Progress")]
        public bool InterpolateProgress = true;
        public float ProgressBarSpeed = 5f;
        public List<SpeedInterval> SpeedIntervals = new List<SpeedInterval>();

        [Header("Delays (secondes, temps non scalÃ©)")]
        public float BeforeEntryFadeDelay = 0f;
        public float AfterEntryFadeDelay = 0.1f;
        public float BeforeSceneActivationDelay = 0.25f;
        public float AfterSceneActivationDelay = 0f;

        [Header("Fades")]
        public float EntryFadeDuration = 0.25f;
        public Ease EntryFadeEase = Ease.InOutCubic;
        public float ExitFadeDuration = 0.2f;
        public Ease ExitFadeEase = Ease.InOutCubic;

        public bool DebugMode = false;
    }
}