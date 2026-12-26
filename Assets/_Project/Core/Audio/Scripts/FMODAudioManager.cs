using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using Core.ServiceLocator;


namespace Core.Audio
{
    /// <summary>
    /// Implémentation FMOD de IAudioService.
    /// À placer sur un GameObject dans la toute première scène du jeu.
    /// </summary>
    public sealed class FMODAudioManager : MonoBehaviour, IAudioService
    {
        // ───────────── Configuration ─────────────

        [Header("Chemins des bus FMOD")]
        [SerializeField] private string masterBusPath = "bus:/";
        [SerializeField] private string musicBusPath = "bus:/Music";
        [SerializeField] private string sfxBusPath = "bus:/SFX";
        [SerializeField] private string uiBusPath = "bus:/UI";

        [Header("Réglages")]
        [SerializeField] private bool loadSettingsOnStart = true;
        [SerializeField] private bool stopNonPersistentOnSceneLoad = true;

        // ───────────── État interne ─────────────

        private struct TrackedInstance
        {
            public EventInstance Instance;
            public bool Persistent;
        }

        private bool _registered;

        private readonly Dictionary<int, TrackedInstance> _instances = new Dictionary<int, TrackedInstance>();
        private readonly List<int> _finishedBuffer = new List<int>(); // réutilisé pour éviter les allocations
        private int _nextId = 1;

        private readonly Dictionary<AudioBus, Bus> _buses = new Dictionary<AudioBus, Bus>();
        private readonly Dictionary<AudioBus, float> _volumes = new Dictionary<AudioBus, float>();
        private readonly Dictionary<AudioBus, bool> _muted = new Dictionary<AudioBus, bool>();
        private readonly HashSet<AudioBus> _warnedMissingBuses = new HashSet<AudioBus>(); // pour n'avertir qu'une fois par bus

        private AudioHandle _musicHandle = AudioHandle.Invalid;
        private FMOD.GUID _musicGuid;

        private const string PrefsPrefix = "audio.volume.";

        // ───────────── Cycle de vie ─────────────

        private void Awake()
        {
            // Garde-fou : si un service audio est déjà enregistré, ce doublon se détruit
            if (GameServiceLocator.IsAvailable<IAudioService>())
            {
                Destroy(gameObject);
                return;
            }

            // Le locator garde la référence, mais c'est Unity qui détruit les objets : il faut ça pour survivre aux scènes
            DontDestroyOnLoad(gameObject);

            GameServiceLocator.Register<IAudioService>(this, GameServiceLocator.ServiceLifecycle.Persistent);
            _registered = true;
        }

        private void Start()
        {
            if (!_registered) return; // c'était un doublon
            if (loadSettingsOnStart) LoadSettings();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Update()
        {
            CleanupFinishedInstances();
        }

        private void OnDestroy()
        {
            // On ne désenregistre que si c'est bien CET objet qui était enregistré
            if (!_registered) return;

            StopAll(includePersistent: true, fadeOut: false);
            GameServiceLocator.Unregister<IAudioService>();
            _registered = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (stopNonPersistentOnSceneLoad && mode == LoadSceneMode.Single)
            {
                StopAll(includePersistent: false, fadeOut: true);
            }
        }

        /// <summary>
        /// Libère les instances qui se sont terminées toutes seules (one-shots longs, sons non-loop).
        /// Sans ça, on garderait des handles et des instances FMOD mortes indéfiniment.
        /// </summary>
        private void CleanupFinishedInstances()
        {
            if (_instances.Count == 0) return;

            _finishedBuffer.Clear();
            foreach (var kvp in _instances)
            {
                var instance = kvp.Value.Instance;
                if (!instance.isValid())
                {
                    _finishedBuffer.Add(kvp.Key);
                    continue;
                }

                instance.getPlaybackState(out PLAYBACK_STATE state);
                if (state == PLAYBACK_STATE.STOPPED)
                {
                    instance.release();
                    _finishedBuffer.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _finishedBuffer.Count; i++)
            {
                _instances.Remove(_finishedBuffer[i]);
            }
        }

        // ───────────── One-shots ─────────────

        public void PlayOneShot(EventReference sound, Vector3 position = default)
        {
            if (sound.IsNull) return;
            RuntimeManager.PlayOneShot(sound, position);
        }

        public void PlayOneShotAttached(EventReference sound, GameObject target)
        {
            if (sound.IsNull || target == null) return;
            RuntimeManager.PlayOneShotAttached(sound, target);
        }

        // ───────────── Variantes par fiche (AudioCue) ─────────────

        public void PlayOneShot(AudioCue cue, Vector3 position = default)
        {
            if (!IsCueValid(cue)) return;
            PlayOneShot(cue.Event, position);
        }

        public void PlayOneShotAttached(AudioCue cue, GameObject target)
        {
            if (!IsCueValid(cue)) return;
            PlayOneShotAttached(cue.Event, target);
        }

        public AudioHandle Play(AudioCue cue, Transform followTarget = null)
        {
            if (!IsCueValid(cue)) return AudioHandle.Invalid;
            return Play(cue.Event, followTarget, cue.Persistent);
        }

        public AudioHandle PlayMusic(AudioCue cue)
        {
            if (!IsCueValid(cue)) return AudioHandle.Invalid;
            return PlayMusic(cue.Event);
        }

        private bool IsCueValid(AudioCue cue)
        {
            if (cue == null)
            {
                Debug.LogError("[Audio] AudioCue manquante (champ non assigné dans l'inspecteur ?).");
                return false;
            }

            if (cue.Event.IsNull)
            {
                Debug.LogWarning($"[Audio] La fiche '{cue.name}' n'a pas d'event FMOD assigné.", cue);
                return false;
            }

            return true;
        }

        // ───────────── Variantes par chemin (string) ─────────────

        public void PlayOneShot(string eventPath, Vector3 position = default)
        {
            if (TryGetReference(eventPath, out EventReference reference))
            {
                PlayOneShot(reference, position);
            }
        }

        public void PlayOneShotAttached(string eventPath, GameObject target)
        {
            if (TryGetReference(eventPath, out EventReference reference))
            {
                PlayOneShotAttached(reference, target);
            }
        }

        public AudioHandle Play(string eventPath, Transform followTarget = null, bool persistent = false)
        {
            if (!TryGetReference(eventPath, out EventReference reference)) return AudioHandle.Invalid;
            return Play(reference, followTarget, persistent);
        }

        /// <summary>
        /// Convertit un chemin FMOD en EventReference. Toutes les variantes string passent par ici,
        /// puis réutilisent le code des variantes EventReference : une seule logique de lecture à maintenir.
        /// </summary>
        private bool TryGetReference(string eventPath, out EventReference reference)
        {
            reference = default;

            if (string.IsNullOrEmpty(eventPath))
            {
                Debug.LogError("[Audio] Chemin d'event vide.");
                return false;
            }

            try
            {
                reference = new EventReference { Guid = RuntimeManager.PathToGUID(eventPath) };
                return !reference.IsNull;
            }
            catch (EventNotFoundException)
            {
                Debug.LogError($"[Audio] Event FMOD introuvable : {eventPath}");
                return false;
            }
        }

        // ───────────── Sons contrôlables ─────────────

        public AudioHandle Play(EventReference sound, Transform followTarget = null, bool persistent = false)
        {
            if (sound.IsNull) return AudioHandle.Invalid;

            EventInstance instance = RuntimeManager.CreateInstance(sound);

            if (followTarget != null)
            {
                RuntimeManager.AttachInstanceToGameObject(instance, followTarget.gameObject);
            }

            instance.start();

            int id = _nextId++;
            _instances[id] = new TrackedInstance { Instance = instance, Persistent = persistent };
            return new AudioHandle(id);
        }

        public void Stop(AudioHandle handle, bool fadeOut = true)
        {
            if (!_instances.TryGetValue(handle.Id, out var tracked)) return;

            if (tracked.Instance.isValid())
            {
                tracked.Instance.stop(fadeOut ? FMOD.Studio.STOP_MODE.ALLOWFADEOUT : FMOD.Studio.STOP_MODE.IMMEDIATE);
                // release() est sûr juste après stop() : FMOD détruit l'instance une fois le fade terminé
                tracked.Instance.release();
            }

            _instances.Remove(handle.Id);
        }

        public void Pause(AudioHandle handle, bool paused)
        {
            if (_instances.TryGetValue(handle.Id, out var tracked) && tracked.Instance.isValid())
            {
                tracked.Instance.setPaused(paused);
            }
        }

        public bool IsPlaying(AudioHandle handle)
        {
            if (!_instances.TryGetValue(handle.Id, out var tracked) || !tracked.Instance.isValid()) return false;

            tracked.Instance.getPlaybackState(out PLAYBACK_STATE state);
            return state == PLAYBACK_STATE.PLAYING || state == PLAYBACK_STATE.STARTING;
        }

        public void SetParameter(AudioHandle handle, string parameterName, float value)
        {
            if (_instances.TryGetValue(handle.Id, out var tracked) && tracked.Instance.isValid())
            {
                tracked.Instance.setParameterByName(parameterName, value);
            }
        }

        public void StopAll(bool includePersistent = false, bool fadeOut = true)
        {
            var ids = new List<int>(_instances.Keys);
            foreach (int id in ids)
            {

                if (!includePersistent && _instances[id].Persistent) continue;
                Stop(new AudioHandle(id), fadeOut);
            }

            if (includePersistent) _musicHandle = AudioHandle.Invalid;
        }
        // ───────────── Musique ─────────────

        public AudioHandle PlayMusic(EventReference music)
        {
            if (music.IsNull) return AudioHandle.Invalid;

            // Même musique déjà en cours : on ne relance pas
            if (_musicHandle.IsValid && IsPlaying(_musicHandle) && _musicGuid.Equals(music.Guid))
            {
                return _musicHandle;
            }

            StopMusic(fadeOut: true);

            _musicHandle = Play(music, followTarget: null, persistent: true);
            _musicGuid = music.Guid;
            return _musicHandle;
        }

        public void StopMusic(bool fadeOut = true)
        {
            if (!_musicHandle.IsValid) return;

            Stop(_musicHandle, fadeOut);
            _musicHandle = AudioHandle.Invalid;
        }

        // ───────────── Paramètres globaux ─────────────

        public void SetGlobalParameter(string parameterName, float value)
        {
            RuntimeManager.StudioSystem.setParameterByName(parameterName, value);
        }

        public float GetGlobalParameter(string parameterName)
        {
            RuntimeManager.StudioSystem.getParameterByName(parameterName, out float value);
            return value;
        }

        // ───────────── Bus ─────────────

        public void SetBusVolume(AudioBus bus, float volume)
        {
            volume = Mathf.Clamp01(volume);
            _volumes[bus] = volume; // mémorisé même si le bus n'existe pas encore dans FMOD
            if (TryGetBus(bus, out Bus fmodBus)) fmodBus.setVolume(volume);
        }

        public float GetBusVolume(AudioBus bus)
        {
            return _volumes.TryGetValue(bus, out float v) ? v : 1f;
        }

        public void SetBusMuted(AudioBus bus, bool muted)
        {
            _muted[bus] = muted;
            if (TryGetBus(bus, out Bus fmodBus)) fmodBus.setMute(muted);
        }

        public bool IsBusMuted(AudioBus bus)
        {
            return _muted.TryGetValue(bus, out bool m) && m;
        }

        public void PauseBus(AudioBus bus, bool paused)
        {
            if (TryGetBus(bus, out Bus fmodBus)) fmodBus.setPaused(paused);
        }

        /// <summary>
        /// Récupération paresseuse : les banks FMOD ne sont pas forcément chargées dès Awake.
        /// </summary>
        private bool TryGetBus(AudioBus bus, out Bus fmodBus)
        {
            if (_buses.TryGetValue(bus, out fmodBus)) return true;

            string path = bus switch
            {
                AudioBus.Master => masterBusPath,
                AudioBus.Music => musicBusPath,
                AudioBus.Sfx => sfxBusPath,
                AudioBus.Ui => uiBusPath,
                _ => masterBusPath
            };

            try
            {
                fmodBus = RuntimeManager.GetBus(path);
                _buses[bus] = fmodBus;
                return true;
            }
            catch (BusNotFoundException)
            {
                // Un avertissement par bus, pas un spam à chaque appel. On réessaiera au prochain appel :
                // si le bus est créé plus tard dans FMOD Studio, il sera pris en compte.
                if (_warnedMissingBuses.Add(bus))
                {
                    Debug.LogWarning($"[Audio] Bus FMOD introuvable : '{path}' ({bus}). Les réglages de ce bus sont ignorés pour l'instant.");
                }

                fmodBus = default;
                return false;
            }
        }

        // ───────────── Sauvegarde ─────────────

        public void SaveSettings()
        {
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                PlayerPrefs.SetFloat(PrefsPrefix + bus, GetBusVolume(bus));
            }
            PlayerPrefs.Save();
        }

        public void LoadSettings()
        {
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                float volume = PlayerPrefs.GetFloat(PrefsPrefix + bus, 1f);
                SetBusVolume(bus, volume);
            }
        }
    }
}
