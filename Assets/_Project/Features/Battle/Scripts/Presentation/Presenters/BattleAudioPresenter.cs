using System;
using System.Collections.Generic;
using Core.Audio;
using Core.ServiceLocator;
using UnityEngine;
using UnityEngine.Timeline;

namespace Features.Battle
{
    public sealed class BattleAudioPresenter : MonoBehaviour
    {
        public enum SignalAudioAction
        {
            PlayOneShot,
            StartLoop,
            StopLoop
        }

        [Serializable]
        public struct SignalAudioBinding
        {
            public SignalAsset Signal;
            public AudioCue Cue;
            public SignalAudioAction Action;
        }

        [Serializable]
        public struct ComboPowerEntry
        {
            public PokerComboType Combo;
            public float PowerValue;
        }

        [Header("UI Cartes")]
        [SerializeField] private AudioCue _cardDrawCue;
        [SerializeField] private AudioCue _cardSelectCue;
        [SerializeField] private AudioCue _cardDeselectCue;
        [SerializeField] private AudioCue _cardDragStartCue;
        [SerializeField] private AudioCue _cardPlayCue;
        [Min(0f), SerializeField] private float _minCardSfxInterval = 0.04f;

        [Header("Puissance de la main (FMOD Global Parameter)")]
        [Tooltip("Laisse vide si le paramètre n'existe pas encore dans FMOD Studio.")]
        [SerializeField] private string _comboPowerParameter = "HandPower";
        [Tooltip("Optionnel : surcharge la valeur envoyée à FMOD pour chaque combo (sinon utilise la valeur int de l'enum).")]
        [SerializeField] private List<ComboPowerEntry> _comboPowerOverrides = new List<ComboPowerEntry>();

        [Header("Combat & Issues (events directs)")]
        [Tooltip("Laisse vide si l'impact/recul est déjà déclenché par la Timeline.")]
        [SerializeField] private AudioCue _playerRecoilCue;
        [Tooltip("Laisse vide si l'impact ennemi est déjà déclenché par la Timeline.")]
        [SerializeField] private AudioCue _enemyDamagedCue;
        [SerializeField] private AudioCue _corruptionCue;
        [SerializeField] private AudioCue _enemyLiberateCue;
        [SerializeField] private AudioCue _victoryCue;
        [SerializeField] private AudioCue _defeatCue;

        [Header("Timeline (Peinture, Spray, Impacts calés à la frame)")]
        [SerializeField] private List<TimelineSignalBridge> _signalBridges = new List<TimelineSignalBridge>();
        [SerializeField] private List<SignalAudioBinding> _signalBindings = new List<SignalAudioBinding>();

        private BattleManager _battleManager;
        private CardSelection _cardSelection;
        private HandPresenter _handPresenter;
        private BattlerBase _playerBattler;
        private BattlerBase _aiBattler;

        private readonly HashSet<TimelineSignalBridge> _subscribedBridges = new HashSet<TimelineSignalBridge>();
        private readonly Dictionary<AudioCue, AudioHandle> _activeLoops = new Dictionary<AudioCue, AudioHandle>();
        private readonly List<AudioHandle> _stopBuffer = new List<AudioHandle>();

        private int _lastSelectedCount;
        private float _lastCardSfxTime = -999f;

        private void OnEnable()
        {
            for (int i = 0; i < _signalBridges.Count; i++)
                SubscribeSignalBridge(_signalBridges[i]);
        }

        private void OnDisable()
        {
            UnsubscribeAllSignalBridges();
            StopAllLoops();
        }

        private void OnDestroy()
        {
            Unbind();
            UnsubscribeAllSignalBridges();
            StopAllLoops();
        }

        /// <summary>
        /// À appeler depuis le contrôleur de scène combat une fois les instances créées.
        /// </summary>
        public void Bind(
            BattleManager battleManager,
            CardSelection cardSelection,
            HandPresenter handPresenter,
            TimelineSignalBridge signalBridge = null)
        {
            Unbind();

            _battleManager = battleManager;
            _cardSelection = cardSelection;
            _handPresenter = handPresenter;

            if (_battleManager != null)
            {
                _battleManager.OnStateChanged += HandleBattleStateChanged;
                _battleManager.OnPlayerHandPlayed += HandlePlayerHandPlayed;

                _playerBattler = _battleManager.Player as BattlerBase;
                if (_playerBattler != null)
                    _playerBattler.OnDamaged += HandlePlayerDamaged;

                _aiBattler = _battleManager.Ai as BattlerBase;
                if (_aiBattler != null)
                    _aiBattler.OnDamaged += HandleEnemyDamaged;
            }

            if (_cardSelection != null)
            {
                _lastSelectedCount = _cardSelection.SelectedCards.Count;
                _cardSelection.OnSelectionChanged += HandleSelectionChanged;
            }

            if (_handPresenter != null)
                _handPresenter.OnCardDragStarted += HandleCardDragStarted;
                _handPresenter.OnCardDealt += HandleCardDealt;

            if (signalBridge != null)
                RegisterSignalBridge(signalBridge);
        }

        public void Unbind()
        {
            if (_battleManager != null)
            {
                _battleManager.OnStateChanged -= HandleBattleStateChanged;
                _battleManager.OnPlayerHandPlayed -= HandlePlayerHandPlayed;
                _battleManager = null;
            }

            if (_playerBattler != null)
            {
                _playerBattler.OnDamaged -= HandlePlayerDamaged;
                _playerBattler = null;
            }

            if (_aiBattler != null)
            {
                _aiBattler.OnDamaged -= HandleEnemyDamaged;
                _aiBattler = null;
            }

            if (_cardSelection != null)
            {
                _cardSelection.OnSelectionChanged -= HandleSelectionChanged;
                _cardSelection = null;
            }

            if (_handPresenter != null)
            {
                _handPresenter.OnCardDragStarted -= HandleCardDragStarted;
                _handPresenter.OnCardDealt -= HandleCardDealt;
                _handPresenter = null;
            }

            _lastSelectedCount = 0;
        }

        public void RegisterSignalBridge(TimelineSignalBridge bridge)
        {
            if (bridge == null)
                return;

            if (!_signalBridges.Contains(bridge))
                _signalBridges.Add(bridge);

            if (isActiveAndEnabled)
                SubscribeSignalBridge(bridge);
        }

        public void UnregisterSignalBridge(TimelineSignalBridge bridge)
        {
            if (bridge == null)
                return;

            _signalBridges.Remove(bridge);
            if (_subscribedBridges.Remove(bridge))
                bridge.OnSignalReceived -= HandleTimelineSignal;
        }

        /// <summary>Pour la pioche initiale hors PlayCards().</summary>
        public void NotifyInitialHandDealt() => PlayCardSfx(_cardDrawCue);

        /// <summary>À brancher dès qu'un event d'altération/corruption existera sur les battlers.</summary>
        public void PlayCorruption() => PlayOneShot(_corruptionCue);

        // ───────────── Handlers ─────────────

        private void HandleSelectionChanged(IReadOnlyList<Card> selectedCards, PokerComboType combo)
        {
            int count = selectedCards != null ? selectedCards.Count : 0;

            if (count > _lastSelectedCount)
                PlayCardSfx(_cardSelectCue);
            else if (count > 0 && count < _lastSelectedCount)
                PlayCardSfx(_cardDeselectCue);

            _lastSelectedCount = count;
        }

        private void HandleCardDragStarted(CardView _)
        {
            PlayCardSfx(_cardDragStartCue);
        }

        private void HandlePlayerHandPlayed(PokerComboType combo, int damage)
        {
            if (combo != PokerComboType.Invalid && !string.IsNullOrEmpty(_comboPowerParameter))
                SetGlobalParameter(_comboPowerParameter, ResolveComboPower(combo));

            PlayOneShot(_cardPlayCue);
        }

        private void HandleCardDealt(CardView _)
        {
            PlayOneShot(_cardDrawCue);
        }

        private void HandlePlayerDamaged(int damage)
        {
            if (damage > 0)
                PlayOneShot(_playerRecoilCue);
        }

        private void HandleEnemyDamaged(int damage)
        {
            if (damage > 0)
                PlayOneShot(_enemyDamagedCue);
        }

        private void HandleBattleStateChanged(BattleState state)
        {
            if (state == BattleState.Victory)
            {
                StopAllLoops();
                PlayOneShot(_enemyLiberateCue);
                PlayOneShot(_victoryCue);
            }
            else if (state == BattleState.Defeat)
            {
                StopAllLoops();
                PlayOneShot(_defeatCue);
            }
        }

        private void HandleTimelineSignal(SignalAsset signal)
        {
            if (signal == null)
                return;

            for (int i = 0; i < _signalBindings.Count; i++)
            {
                SignalAudioBinding binding = _signalBindings[i];
                if (binding.Signal != signal || binding.Cue == null)
                    continue;

                switch (binding.Action)
                {
                    case SignalAudioAction.PlayOneShot:
                        PlayOneShot(binding.Cue);
                        break;
                    case SignalAudioAction.StartLoop:
                        StartLoop(binding.Cue);
                        break;
                    case SignalAudioAction.StopLoop:
                        StopLoop(binding.Cue);
                        break;
                }
            }
        }

        // ───────────── Utilitaires internes ─────────────

        private void SubscribeSignalBridge(TimelineSignalBridge bridge)
        {
            if (bridge == null || !_subscribedBridges.Add(bridge))
                return;

            bridge.OnSignalReceived += HandleTimelineSignal;
        }

        private void UnsubscribeAllSignalBridges()
        {
            foreach (TimelineSignalBridge bridge in _subscribedBridges)
            {
                if (bridge != null)
                    bridge.OnSignalReceived -= HandleTimelineSignal;
            }

            _subscribedBridges.Clear();
        }

        private float ResolveComboPower(PokerComboType combo)
        {
            for (int i = 0; i < _comboPowerOverrides.Count; i++)
            {
                if (_comboPowerOverrides[i].Combo == combo)
                    return _comboPowerOverrides[i].PowerValue;
            }

            return (int)combo;
        }

        private void PlayCardSfx(AudioCue cue)
        {
            if (cue == null)
                return;

            if (Time.unscaledTime - _lastCardSfxTime < _minCardSfxInterval)
                return;

            _lastCardSfxTime = Time.unscaledTime;
            PlayOneShot(cue);
        }

        private void StartLoop(AudioCue cue)
        {
            if (cue == null || !GameServiceLocator.IsAvailable<IAudioService>())
                return;

            StopLoop(cue, fadeOut: false);

            AudioHandle handle = GameServiceLocator.Get<IAudioService>().Play(cue);
            if (handle.IsValid)
                _activeLoops[cue] = handle;
        }

        private void StopLoop(AudioCue cue, bool fadeOut = true)
        {
            if (cue == null || !_activeLoops.TryGetValue(cue, out AudioHandle handle))
                return;

            _activeLoops.Remove(cue);

            if (handle.IsValid && GameServiceLocator.IsAvailable<IAudioService>())
                GameServiceLocator.Get<IAudioService>().Stop(handle, fadeOut);
        }

        private void StopAllLoops(bool fadeOut = true)
        {
            if (_activeLoops.Count == 0)
                return;

            _stopBuffer.Clear();
            foreach (AudioHandle handle in _activeLoops.Values)
                _stopBuffer.Add(handle);

            _activeLoops.Clear();

            if (!GameServiceLocator.IsAvailable<IAudioService>())
                return;

            IAudioService audio = GameServiceLocator.Get<IAudioService>();
            for (int i = 0; i < _stopBuffer.Count; i++)
            {
                if (_stopBuffer[i].IsValid)
                    audio.Stop(_stopBuffer[i], fadeOut);
            }
        }

        private static void PlayOneShot(AudioCue cue)
        {
            if (cue == null || !GameServiceLocator.IsAvailable<IAudioService>())
                return;

            GameServiceLocator.Get<IAudioService>().PlayOneShot(cue);
        }

        private static void SetGlobalParameter(string parameterName, float value)
        {
            if (!GameServiceLocator.IsAvailable<IAudioService>())
                return;

            GameServiceLocator.Get<IAudioService>().SetGlobalParameter(parameterName, value);
        }
    }
}