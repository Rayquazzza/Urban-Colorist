using System;
using System.Collections.Generic;
using Core.Audio;
using Core.ServiceLocator;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Features.Settings
{
    public enum SettingsTab
    {
        Graphics,
        Audio,
        Controls
    }

    [RequireComponent(typeof(UIDocument))]
    public sealed class SettingsScreenController : MonoBehaviour
    {
        private const string HiddenClass = "hidden";
        private const string ActiveTabClass = "tab-button--active";
        private const string FocusedRowClass = "setting-row--focused";
        private const string SliderFillName = "slider-fill";
        private const float SliderStep = 0.05f;

        [Header("Behavior")]
        [Tooltip("Cocher uniquement pour tester l'écran seul dans une scène dédiée.")]
        [SerializeField] private bool _startOpen;

        [Header("Optional URP Brightness")]
        [Tooltip("Volume global URP contenant un override ColorAdjustments (facultatif).")]
        [SerializeField] private Volume _brightnessVolume;

        private readonly SettingsData _data = new SettingsData();
        private readonly List<Action> _unbindActions = new List<Action>();
        private List<Vector2Int> _resolutions = new List<Vector2Int>();

        private UIDocument _uiDocument;
        private VisualElement _root;
        private Label _sectionTitle;
        private Label _infoTitle;
        private Label _infoDescription;
        private VisualElement _focusedRow;

        private Button _tabGraphics;
        private Button _tabAudio;
        private Button _tabControls;

        private VisualElement _panelGraphics;
        private VisualElement _panelAudio;
        private VisualElement _panelControls;

        private Label _screenModeValue;
        private Label _resolutionValue;
        private Label _vsyncValue;
        private Label _fpsLimitValue;
        private Label _qualityValue;
        private Label _muteValue;

        private Slider _brightnessSlider;
        private Label _brightnessPercent;
        private VisualElement _brightnessFill;

        private Slider _masterSlider;
        private Label _masterPercent;
        private VisualElement _masterFill;

        private Slider _musicSlider;
        private Label _musicPercent;
        private VisualElement _musicFill;

        private Slider _sfxSlider;
        private Label _sfxPercent;
        private VisualElement _sfxFill;

        private Slider _uiSlider;
        private Label _uiPercent;
        private VisualElement _uiFill;

        private SettingsTab _activeTab = SettingsTab.Graphics;
        private bool _isOpen;
        private int _resolutionIndex;

        public bool IsOpen => _isOpen;
        public event Action OnClosed;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
            _resolutions = SettingsData.GetAvailableResolutions();
            _data.Load();
            SyncResolutionIndexFromData();
            _data.ApplyGraphics(_brightnessVolume);
        }

        private void OnEnable()
        {
            BindUI();
            RefreshAllValues();
            SwitchTab(_activeTab);

            if (_startOpen)
                Open();
            else
                Close(notify: false);
        }

        private void OnDisable()
        {
            UnbindAll();
        }

        public void Open()
        {
            _isOpen = true;
            RefreshAllValues();
            SwitchTab(_activeTab);
            _root?.RemoveFromClassList(HiddenClass);
        }

        public void Close() => Close(notify: true);

        private void Close(bool notify)
        {
            _isOpen = false;
            _root?.AddToClassList(HiddenClass);
            if (notify)
                OnClosed?.Invoke();
        }

        private void BindUI()
        {
            UnbindAll();

            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
                return;

            VisualElement docRoot = _uiDocument.rootVisualElement;
            _root = docRoot.Q<VisualElement>("settings-root");
            _sectionTitle = docRoot.Q<Label>("section-title");
            _infoTitle = docRoot.Q<Label>("info-title");
            _infoDescription = docRoot.Q<Label>("info-description");

            _tabGraphics = docRoot.Q<Button>("tab-graphics");
            _tabAudio = docRoot.Q<Button>("tab-audio");
            _tabControls = docRoot.Q<Button>("tab-controls");

            _panelGraphics = docRoot.Q<VisualElement>("panel-graphics");
            _panelAudio = docRoot.Q<VisualElement>("panel-audio");
            _panelControls = docRoot.Q<VisualElement>("panel-controls");

            BindButton(_tabGraphics, () => SwitchTab(SettingsTab.Graphics));
            BindButton(_tabAudio, () => SwitchTab(SettingsTab.Audio));
            BindButton(_tabControls, () => SwitchTab(SettingsTab.Controls));

            BindButton(docRoot.Q<Button>("reset-button"), HandleResetClicked);
            BindButton(docRoot.Q<Button>("back-button"), () => Close());

            // ===== GRAPHISMES =====
            _screenModeValue = docRoot.Q<Label>("screen-mode-value");
            BindCycle(docRoot, "screen-mode-prev", "screen-mode-next", StepScreenMode);

            _resolutionValue = docRoot.Q<Label>("resolution-value");
            BindCycle(docRoot, "resolution-prev", "resolution-next", StepResolution);

            _vsyncValue = docRoot.Q<Label>("vsync-value");
            BindCycle(docRoot, "vsync-prev", "vsync-next", _ => ToggleVSync());

            _fpsLimitValue = docRoot.Q<Label>("fps-limit-value");
            BindCycle(docRoot, "fps-limit-prev", "fps-limit-next", StepFpsLimit);

            _qualityValue = docRoot.Q<Label>("quality-value");
            BindCycle(docRoot, "quality-prev", "quality-next", StepQuality);

            BindSlider(
                docRoot,
                "brightness",
                out _brightnessSlider,
                out _brightnessPercent,
                out _brightnessFill,
                OnBrightnessChanged);

            // ===== AUDIO =====
            BindSlider(
                docRoot,
                "master-volume",
                out _masterSlider,
                out _masterPercent,
                out _masterFill,
                v => SetBusVolume(AudioBus.Master, v, _masterPercent, _masterFill));

            BindSlider(
                docRoot,
                "music-volume",
                out _musicSlider,
                out _musicPercent,
                out _musicFill,
                v => SetBusVolume(AudioBus.Music, v, _musicPercent, _musicFill));

            BindSlider(
                docRoot,
                "sfx-volume",
                out _sfxSlider,
                out _sfxPercent,
                out _sfxFill,
                v => SetBusVolume(AudioBus.Sfx, v, _sfxPercent, _sfxFill));

            BindSlider(
                docRoot,
                "ui-volume",
                out _uiSlider,
                out _uiPercent,
                out _uiFill,
                v => SetBusVolume(AudioBus.Ui, v, _uiPercent, _uiFill));

            _muteValue = docRoot.Q<Label>("mute-value");
            BindCycle(docRoot, "mute-prev", "mute-next", _ => ToggleMute());

            // ===== DESCRIPTIONS (SURVOL + FOCUS) =====
            RegisterInfo(docRoot, "row-screen-mode", "Mode d'écran",
                "Choisit entre Plein écran exclusif, Sans bordure (recommandé pour changer de fenêtre rapidement) et Fenêtré.");
            RegisterInfo(docRoot, "row-resolution", "Résolution",
                "Définit la taille d'affichage du jeu. Une résolution plus élevée améliore la netteté mais demande plus de ressources.");
            RegisterInfo(docRoot, "row-vsync", "Synchronisation verticale (V-Sync)",
                "Synchronise l'image avec le taux de rafraîchissement de l'écran pour éviter le déchirement. Désactive pour débloquer la limite de FPS.");
            RegisterInfo(docRoot, "row-fps-limit", "Limite de FPS",
                "Plafonne le nombre d'images par seconde pour réduire la chauffe et la consommation. Ignoré tant que V-Sync est activé.");
            RegisterInfo(docRoot, "row-quality", "Qualité graphique",
                "Applique le profil de rendu URP configuré dans les Quality Settings du projet.");
            RegisterInfo(docRoot, "row-brightness", "Luminosité",
                "Ajuste l'exposition globale du rendu (nécessite un Volume URP avec ColorAdjustments assigné).");

            RegisterInfo(docRoot, "row-master-volume", "Volume général",
                "Contrôle le niveau global de l'ensemble du jeu.");
            RegisterInfo(docRoot, "row-music-volume", "Musique",
                "Ajuste le volume des musiques de la map, des menus et des combats.");
            RegisterInfo(docRoot, "row-sfx-volume", "Effets sonores",
                "Ajuste le volume des attaques, impacts et effets en combat.");
            RegisterInfo(docRoot, "row-ui-volume", "Interface",
                "Ajuste le volume des clics, survols et transitions de menu.");
            RegisterInfo(docRoot, "row-mute", "Muet",
                "Coupe immédiatement l'ensemble du bus principal sans perdre tes réglages de volume.");

            RegisterInfo(docRoot, "row-ctrl-select", "Sélectionner une carte",
                "Sélectionne ou désélectionne une carte de ta main pendant le combat.");
            RegisterInfo(docRoot, "row-ctrl-play", "Jouer la main",
                "Fais glisser la pile sélectionnée vers le haut pour déclencher la combinaison.");
            RegisterInfo(docRoot, "row-ctrl-cancel", "Annuler / Retour",
                "Ferme le menu actif ou annule l'action en cours.");
            RegisterInfo(docRoot, "row-ctrl-pause", "Pause",
                "Ouvre le menu pause et l'accès aux options en partie.");
        }

        private void UnbindAll()
        {
            for (int i = 0; i < _unbindActions.Count; i++)
                _unbindActions[i]?.Invoke();

            _unbindActions.Clear();
            _focusedRow = null;
        }

        private void SwitchTab(SettingsTab tab)
        {
            _activeTab = tab;

            _tabGraphics?.EnableInClassList(ActiveTabClass, tab == SettingsTab.Graphics);
            _tabAudio?.EnableInClassList(ActiveTabClass, tab == SettingsTab.Audio);
            _tabControls?.EnableInClassList(ActiveTabClass, tab == SettingsTab.Controls);

            _panelGraphics?.EnableInClassList(HiddenClass, tab != SettingsTab.Graphics);
            _panelAudio?.EnableInClassList(HiddenClass, tab != SettingsTab.Audio);
            _panelControls?.EnableInClassList(HiddenClass, tab != SettingsTab.Controls);

            if (_sectionTitle != null)
            {
                _sectionTitle.text = tab switch
                {
                    SettingsTab.Graphics => "GRAPHISMES",
                    SettingsTab.Audio => "AUDIO",
                    SettingsTab.Controls => "CONTRÔLES",
                    _ => "OPTIONS"
                };
            }

            ClearRowFocus();

            switch (tab)
            {
                case SettingsTab.Graphics:
                    SetInfo("Graphismes", "Ajuste l'affichage, la fluidité et la qualité visuelle du jeu.");
                    break;
                case SettingsTab.Audio:
                    SetInfo("Audio", "Règle indépendamment les volumes de la musique, des effets sonores et de l'interface.");
                    break;
                case SettingsTab.Controls:
                    SetInfo("Contrôles", "Aperçu placeholder des touches. La reconfiguration sera ajoutée plus tard via l'Input System.");
                    break;
            }
        }

        private void RefreshAllValues()
        {
            // Graphismes
            if (_screenModeValue != null)
                _screenModeValue.text = SettingsData.GetScreenModeLabel(SettingsData.SupportedScreenModes[_data.ScreenModeIndex]);

            if (_resolutionValue != null && _resolutions.Count > 0)
            {
                Vector2Int res = _resolutions[Mathf.Clamp(_resolutionIndex, 0, _resolutions.Count - 1)];
                _resolutionValue.text = $"{res.x} x {res.y}";
            }

            if (_vsyncValue != null)
                _vsyncValue.text = _data.VSyncEnabled ? "Activé" : "Désactivé";

            if (_fpsLimitValue != null)
                _fpsLimitValue.text = SettingsData.GetFpsLimitLabel(SettingsData.SupportedFpsLimits[_data.FpsLimitIndex]);

            if (_qualityValue != null)
            {
                string[] names = QualitySettings.names;
                _qualityValue.text = names.Length > 0
                    ? names[Mathf.Clamp(_data.QualityIndex, 0, names.Length - 1)]
                    : "Défaut";
            }

            SetSliderVisual(_brightnessSlider, _brightnessPercent, _brightnessFill, _data.Brightness);

            // Audio
            IAudioService audio = GetAudioService();
            float master = audio != null ? audio.GetBusVolume(AudioBus.Master) : 1f;
            float music = audio != null ? audio.GetBusVolume(AudioBus.Music) : 1f;
            float sfx = audio != null ? audio.GetBusVolume(AudioBus.Sfx) : 1f;
            float ui = audio != null ? audio.GetBusVolume(AudioBus.Ui) : 1f;
            bool muted = audio != null && audio.IsBusMuted(AudioBus.Master);

            SetSliderVisual(_masterSlider, _masterPercent, _masterFill, master);
            SetSliderVisual(_musicSlider, _musicPercent, _musicFill, music);
            SetSliderVisual(_sfxSlider, _sfxPercent, _sfxFill, sfx);
            SetSliderVisual(_uiSlider, _uiPercent, _uiFill, ui);

            if (_muteValue != null)
                _muteValue.text = muted ? "Activé" : "Désactivé";
        }

        // ===================== ACTIONS GRAPHISMES =====================

        private void StepScreenMode(int delta)
        {
            _data.ScreenModeIndex = WrapIndex(_data.ScreenModeIndex + delta, SettingsData.SupportedScreenModes.Length);
            ApplyAndSaveGraphics();
        }

        private void StepResolution(int delta)
        {
            if (_resolutions.Count == 0) return;
            _resolutionIndex = WrapIndex(_resolutionIndex + delta, _resolutions.Count);
            Vector2Int res = _resolutions[_resolutionIndex];
            _data.ResolutionWidth = res.x;
            _data.ResolutionHeight = res.y;
            ApplyAndSaveGraphics();
        }

        private void ToggleVSync()
        {
            _data.VSyncEnabled = !_data.VSyncEnabled;
            ApplyAndSaveGraphics();
        }

        private void StepFpsLimit(int delta)
        {
            _data.FpsLimitIndex = WrapIndex(_data.FpsLimitIndex + delta, SettingsData.SupportedFpsLimits.Length);
            ApplyAndSaveGraphics();
        }

        private void StepQuality(int delta)
        {
            int count = QualitySettings.names.Length;
            if (count == 0) return;
            _data.QualityIndex = WrapIndex(_data.QualityIndex + delta, count);
            ApplyAndSaveGraphics();
        }

        private void OnBrightnessChanged(float value)
        {
            _data.Brightness = Mathf.Clamp01(value);
            _data.ApplyBrightness(_brightnessVolume);
            _data.Save();
            UpdateSliderLabels(_brightnessPercent, _brightnessFill, _data.Brightness);
        }

        private void ApplyAndSaveGraphics()
        {
            _data.ApplyGraphics(_brightnessVolume);
            _data.Save();
            RefreshAllValues();
        }

        private void SyncResolutionIndexFromData()
        {
            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].x == _data.ResolutionWidth && _resolutions[i].y == _data.ResolutionHeight)
                {
                    _resolutionIndex = i;
                    return;
                }
            }

            _resolutionIndex = Mathf.Max(0, _resolutions.Count - 1);
        }

        // ===================== ACTIONS AUDIO =====================

        private void SetBusVolume(AudioBus bus, float value, Label percentLabel, VisualElement fill)
        {
            float clamped = Mathf.Clamp01(value);
            IAudioService audio = GetAudioService();
            if (audio != null)
            {
                audio.SetBusVolume(bus, clamped);
                audio.SaveSettings();
            }

            UpdateSliderLabels(percentLabel, fill, clamped);
        }

        private void ToggleMute()
        {
            IAudioService audio = GetAudioService();
            if (audio != null)
            {
                bool nextMuted = !audio.IsBusMuted(AudioBus.Master);
                audio.SetBusMuted(AudioBus.Master, nextMuted);
                audio.SaveSettings();
            }

            RefreshAllValues();
        }

        private static IAudioService GetAudioService()
        {
            return GameServiceLocator.IsAvailable<IAudioService>()
                ? GameServiceLocator.Get<IAudioService>()
                : null;
        }

        // ===================== RESET =====================

        private void HandleResetClicked()
        {
            switch (_activeTab)
            {
                case SettingsTab.Graphics:
                    _data.ResetGraphicsToDefaults();
                    SyncResolutionIndexFromData();
                    ApplyAndSaveGraphics();
                    SetInfo("Graphismes réinitialisés", "Les paramètres d'affichage ont été remis par défaut.");
                    break;

                case SettingsTab.Audio:
                    IAudioService audio = GetAudioService();
                    if (audio != null)
                    {
                        audio.SetBusVolume(AudioBus.Master, 1f);
                        audio.SetBusVolume(AudioBus.Music, 1f);
                        audio.SetBusVolume(AudioBus.Sfx, 1f);
                        audio.SetBusVolume(AudioBus.Ui, 1f);
                        audio.SetBusMuted(AudioBus.Master, false);
                        audio.SaveSettings();
                    }
                    RefreshAllValues();
                    SetInfo("Audio réinitialisé", "Tous les volumes ont été remis à 100%.");
                    break;

                case SettingsTab.Controls:
                    SetInfo("Contrôles", "Aucune touche personnalisée à réinitialiser pour le moment.");
                    break;
            }
        }

        // ===================== HELPERS UI =====================

        private void BindButton(Button button, Action onClick)
        {
            if (button == null || onClick == null) return;
            button.clicked += onClick;
            _unbindActions.Add(() => button.clicked -= onClick);
        }

        private void BindCycle(VisualElement docRoot, string prevName, string nextName, Action<int> onStep)
        {
            BindButton(docRoot.Q<Button>(prevName), () => onStep(-1));
            BindButton(docRoot.Q<Button>(nextName), () => onStep(1));
        }

        private void BindSlider(
            VisualElement docRoot,
            string prefix,
            out Slider slider,
            out Label percentLabel,
            out VisualElement fill,
            Action<float> onValueChanged)
        {
            slider = docRoot.Q<Slider>($"{prefix}-slider");
            percentLabel = docRoot.Q<Label>($"{prefix}-percent");
            fill = EnsureSliderFill(slider);

            if (slider != null)
            {
                Slider capturedSlider = slider;
                EventCallback<ChangeEvent<float>> callback = evt => onValueChanged?.Invoke(evt.newValue);
                capturedSlider.RegisterValueChangedCallback(callback);
                _unbindActions.Add(() => capturedSlider.UnregisterValueChangedCallback(callback));

                BindButton(docRoot.Q<Button>($"{prefix}-prev"),
                    () => capturedSlider.value = Mathf.Clamp01(capturedSlider.value - SliderStep));

                BindButton(docRoot.Q<Button>($"{prefix}-next"),
                    () => capturedSlider.value = Mathf.Clamp01(capturedSlider.value + SliderStep));
            }
        }

        private void RegisterInfo(VisualElement docRoot, string rowName, string title, string description)
        {
            VisualElement row = docRoot.Q<VisualElement>(rowName);
            if (row == null) return;

            EventCallback<PointerEnterEvent> onHover = _ => FocusRow(row, title, description);
            EventCallback<FocusInEvent> onFocus = _ => FocusRow(row, title, description);

            row.RegisterCallback(onHover);
            row.RegisterCallback(onFocus);

            _unbindActions.Add(() =>
            {
                row.UnregisterCallback(onHover);
                row.UnregisterCallback(onFocus);
            });
        }

        private void FocusRow(VisualElement row, string title, string description)
        {
            if (_focusedRow != row)
            {
                _focusedRow?.RemoveFromClassList(FocusedRowClass);
                _focusedRow = row;
                _focusedRow?.AddToClassList(FocusedRowClass);
            }

            SetInfo(title, description);
        }

        private void ClearRowFocus()
        {
            _focusedRow?.RemoveFromClassList(FocusedRowClass);
            _focusedRow = null;
        }

        private void SetInfo(string title, string description)
        {
            if (_infoTitle != null) _infoTitle.text = title;
            if (_infoDescription != null) _infoDescription.text = description;
        }

        private static VisualElement EnsureSliderFill(Slider slider)
        {
            if (slider == null) return null;

            VisualElement tracker = slider.Q(className: "unity-base-slider__tracker");
            if (tracker == null) return null;

            VisualElement existing = tracker.Q(SliderFillName);
            if (existing != null) return existing;

            var fill = new VisualElement { name = SliderFillName };
            fill.AddToClassList(SliderFillName);
            fill.pickingMode = PickingMode.Ignore;
            tracker.Insert(0, fill);
            return fill;
        }

        private static void SetSliderVisual(Slider slider, Label percentLabel, VisualElement fill, float value)
        {
            float clamped = Mathf.Clamp01(value);
            slider?.SetValueWithoutNotify(clamped);
            UpdateSliderLabels(percentLabel, fill, clamped);
        }

        private static void UpdateSliderLabels(Label percentLabel, VisualElement fill, float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (percentLabel != null)
                percentLabel.text = $"{Mathf.RoundToInt(clamped * 100f)}%";

            if (fill != null)
                fill.style.width = Length.Percent(clamped * 100f);
        }

        private static int WrapIndex(int index, int count)
        {
            return count <= 0 ? 0 : ((index % count) + count) % count;
        }
    }
}