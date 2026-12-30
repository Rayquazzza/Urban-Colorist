using System;
using System.Collections.Generic;
using Core.Audio;
using Core.ServiceLocator;
using UnityEngine;
using Yarn.Unity;

namespace Features.Dialogue
{
    [RequireComponent(typeof(DialogueRunner))]
    [RequireComponent(typeof(UIToolkitDialoguePresenter))]
    public sealed class DialogueAudioPresenter : MonoBehaviour
    {
        private const string RadioDuckCommand = "radio_duck";

        [Serializable]
        private struct SpeakerVoiceEntry
        {
            public string SpeakerName;
            public AudioCue BlipCue;
            [Min(0f)] public float MinBlipInterval;
        }

        [Header("Boîte de dialogue")]
        [SerializeField] private AudioCue _boxOpenCue;
        [SerializeField] private AudioCue _boxCloseCue;

        [Header("Bips de texte")]
        [SerializeField] private AudioCue _defaultBlipCue;
        [Min(0f), SerializeField] private float _defaultMinBlipInterval = 0.06f;
        [SerializeField] private List<SpeakerVoiceEntry> _speakerVoices = new List<SpeakerVoiceEntry>();

        [Header("Radio / Agence")]
        [SerializeField] private string _radioSpeakerName = "Agence";
        [SerializeField] private AudioCue _radioStaticCue;
        [Tooltip("Coche si le grésillement est une boucle continue à couper quand un autre personnage parle.")]
        [SerializeField] private bool _loopRadioStatic;
        [SerializeField] private AudioCue _radioDuckSnapshotCue;

        private DialogueRunner _runner;
        private UIToolkitDialoguePresenter _presenter;
        private float _lastBlipTime = -999f;

        private AudioHandle _radioStaticHandle = AudioHandle.Invalid;
        private AudioHandle _radioDuckHandle = AudioHandle.Invalid;

        private void Awake()
        {
            _runner = GetComponent<DialogueRunner>();
            _presenter = GetComponent<UIToolkitDialoguePresenter>();
            _runner.AddCommandHandler<string>(RadioDuckCommand, HandleRadioDuckCommand);
        }

        private void OnEnable()
        {
            if (_presenter == null)
                return;

            _presenter.OnDialogueBoxOpened += HandleBoxOpened;
            _presenter.OnDialogueBoxClosed += HandleBoxClosed;
            _presenter.OnLineStarted += HandleLineStarted;
            _presenter.OnCharacterRevealed += HandleCharacterRevealed;
        }

        private void OnDisable()
        {
            if (_presenter != null)
            {
                _presenter.OnDialogueBoxOpened -= HandleBoxOpened;
                _presenter.OnDialogueBoxClosed -= HandleBoxClosed;
                _presenter.OnLineStarted -= HandleLineStarted;
                _presenter.OnCharacterRevealed -= HandleCharacterRevealed;
            }

            StopRadioEffects();
        }

        private void OnDestroy()
        {
            StopRadioEffects();

            if (_runner != null)
                _runner.RemoveCommandHandler(RadioDuckCommand);
        }

        private void HandleBoxOpened()
        {
            _lastBlipTime = -999f;
            PlayOneShotCue(_boxOpenCue);
        }

        private void HandleBoxClosed()
        {
            StopRadioEffects();
            PlayOneShotCue(_boxCloseCue);
        }

        private void HandleLineStarted(string speaker)
        {
            _lastBlipTime = -999f;

            bool isRadioSpeaker = !string.IsNullOrEmpty(_radioSpeakerName)
                && string.Equals(speaker, _radioSpeakerName, StringComparison.OrdinalIgnoreCase);

            if (isRadioSpeaker)
            {
                if (_loopRadioStatic)
                {
                    if (!_radioStaticHandle.IsValid || !IsHandlePlaying(_radioStaticHandle))
                        _radioStaticHandle = PlayControlledCue(_radioStaticCue);
                }
                else
                {
                    PlayOneShotCue(_radioStaticCue);
                }
            }
            else
            {
                StopHandle(ref _radioStaticHandle);
            }
        }

        private void HandleCharacterRevealed(string speaker, char character)
        {
            if (!char.IsLetterOrDigit(character))
                return;

            AudioCue cue = _defaultBlipCue;
            float minInterval = _defaultMinBlipInterval;

            if (TryGetSpeakerVoice(speaker, out SpeakerVoiceEntry entry))
            {
                if (entry.BlipCue != null)
                    cue = entry.BlipCue;

                if (entry.MinBlipInterval > 0f)
                    minInterval = entry.MinBlipInterval;
            }

            if (cue == null || Time.time - _lastBlipTime < minInterval)
                return;

            _lastBlipTime = Time.time;
            PlayOneShotCue(cue);
        }

        private void HandleRadioDuckCommand(string state)
        {
            string normalized = state != null ? state.Trim().ToLowerInvariant() : string.Empty;
            bool enable = normalized == "on" || normalized == "true" || normalized == "1";

            if (enable)
            {
                if (_radioDuckHandle.IsValid || _radioDuckSnapshotCue == null)
                    return;

                _radioDuckHandle = PlayControlledCue(_radioDuckSnapshotCue);
            }
            else
            {
                StopHandle(ref _radioDuckHandle);
            }
        }

        private void StopRadioEffects()
        {
            StopHandle(ref _radioStaticHandle);
            StopHandle(ref _radioDuckHandle);
        }

        private bool TryGetSpeakerVoice(string speaker, out SpeakerVoiceEntry result)
        {
            if (!string.IsNullOrEmpty(speaker))
            {
                for (int i = 0; i < _speakerVoices.Count; i++)
                {
                    SpeakerVoiceEntry entry = _speakerVoices[i];
                    if (!string.IsNullOrEmpty(entry.SpeakerName)
                        && string.Equals(entry.SpeakerName, speaker, StringComparison.OrdinalIgnoreCase))
                    {
                        result = entry;
                        return true;
                    }
                }
            }

            result = default;
            return false;
        }

        private static void PlayOneShotCue(AudioCue cue)
        {
            if (cue == null || !GameServiceLocator.IsAvailable<IAudioService>())
                return;

            GameServiceLocator.Get<IAudioService>().PlayOneShot(cue);
        }

        private static AudioHandle PlayControlledCue(AudioCue cue)
        {
            if (cue == null || !GameServiceLocator.IsAvailable<IAudioService>())
                return AudioHandle.Invalid;

            return GameServiceLocator.Get<IAudioService>().Play(cue);
        }

        private static bool IsHandlePlaying(AudioHandle handle)
        {
            if (!handle.IsValid || !GameServiceLocator.IsAvailable<IAudioService>())
                return false;

            return GameServiceLocator.Get<IAudioService>().IsPlaying(handle);
        }

        private static void StopHandle(ref AudioHandle handle, bool fadeOut = true)
        {
            if (!handle.IsValid)
                return;

            if (GameServiceLocator.IsAvailable<IAudioService>())
                GameServiceLocator.Get<IAudioService>().Stop(handle, fadeOut);

            handle = AudioHandle.Invalid;
        }
    }
}