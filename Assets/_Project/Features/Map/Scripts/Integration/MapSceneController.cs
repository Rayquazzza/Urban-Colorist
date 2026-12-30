using Core.Dialogue;
using Core.Events;
using Core.GameFlow;
using Core.ServiceLocator;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public struct MapDialogueRule
{
    public int NodeIndex;
    public string YarnNodeName;
    public bool RequireLastBattleWon;
}

namespace Features.Map
{
    public sealed class MapSceneController : MonoBehaviour
    {
        [Header("UI References (Canvas)")]
        [SerializeField] private List<MapNodeView> _nodes = new List<MapNodeView>();
        [SerializeField] private List<MapPathSegment> _pathSegments = new List<MapPathSegment>();
        [SerializeField] private PlayerSprayMarker _sprayMarker;

        [Header("Navigation & Level Panel")]
        [SerializeField] private Button _backButton;
        [SerializeField] private GameObject _levelInfoPanel;
        [SerializeField] private TextMeshProUGUI _levelTitleText;
        [SerializeField] private Button _playLevelButton;
        [SerializeField] private TextMeshProUGUI _playLevelButtonText;
        [Tooltip("Optionnel : bouton/image invisible plein écran derrière les nœuds pour fermer le panel en cliquant ailleurs.")]
        [SerializeField] private Button _closePanelBackdropButton;
        [SerializeField] private string _playLabel = "Combattre";
        [SerializeField] private string _replayLabel = "Rejouer";

        [Header("Data")]
        [SerializeField] private MapRouteData _defaultRoute;
        [SerializeField] private List<MapRouteData> _routes = new List<MapRouteData>();

        [Header("Animation")]
        [SerializeField] private float _markerMoveDuration = 0.6f;
        [SerializeField] private bool _moveMarkerToFirstNodeAfterIntro = true;
        [SerializeField] private float _panelPopDuration = 0.2f;

        [Header("Dialogue")]
        [SerializeField] private List<MapDialogueRule> _dialogueRules = new List<MapDialogueRule>();

        private MapPresenter _presenter;
        private Vector3 _panelBaseScale = Vector3.one;
        private Tween _panelTween;
        private bool _navigationSent;

        private void Awake()
        {
            if (_levelInfoPanel != null)
            {
                _panelBaseScale = _levelInfoPanel.transform.localScale;
                _levelInfoPanel.SetActive(false);
            }

            if (_backButton != null)
                _backButton.onClick.AddListener(HandleBackClicked);

            if (_playLevelButton != null)
                _playLevelButton.onClick.AddListener(HandlePlayLevelClicked);

            if (_closePanelBackdropButton != null)
                _closePanelBackdropButton.onClick.AddListener(HandleClosePanelClicked);
        }

        private void Start()
        {
            IRunStateReader runState;
            if (GameServiceLocator.IsAvailable<IGameManager>())
            {
                runState = GameServiceLocator.Get<IGameManager>().RunState;
            }
            else
            {
                Debug.LogWarning("[MapSceneController] IGameManager absent (scene lancee hors Bootstrap) : etat temporaire cree.");
                runState = new RunState();
            }

            MapRouteData route = ResolveRoute(runState.CurrentRouteId);
            if (route == null)
            {
                Debug.LogError("[MapSceneController] Aucun MapRouteData assigne.");
                return;
            }

            Canvas.ForceUpdateCanvases();

            var progress = new MapProgress(route, runState);
            bool animateFromPrevious = runState.LastBattleWon && runState.CurrentNodeIndex > 0;
            bool hasDialogue = TryGetDialogueRule(runState, out MapDialogueRule matchingRule);
            bool waitIntroDialogue = hasDialogue && progress.IsEnteringFromStart && !animateFromPrevious;

            _presenter = new MapPresenter(
                progress,
                _nodes,
                _pathSegments,
                _sprayMarker,
                animateFromPrevious,
                _markerMoveDuration,
                _moveMarkerToFirstNodeAfterIntro,
                deferIntroReveal: waitIntroDialogue);

            _presenter.OnNodeFocused += HandleNodeFocused;
            _presenter.OnFocusCleared += HideLevelPanel;

            if (!hasDialogue)
                return;

            if (waitIntroDialogue)
            {
                StartCoroutine(PlayDialogueDelayed(
                    matchingRule.YarnNodeName,
                    0f,
                    () => _presenter?.PlayPendingIntroReveal()));
            }
            else
            {
                StartCoroutine(PlayDialogueDelayed(
                    matchingRule.YarnNodeName,
                    animateFromPrevious ? _markerMoveDuration : 0f,
                    onComplete: null));
            }
        }

        private void OnDestroy()
        {
            _panelTween?.Kill();

            if (_backButton != null)
                _backButton.onClick.RemoveListener(HandleBackClicked);

            if (_playLevelButton != null)
                _playLevelButton.onClick.RemoveListener(HandlePlayLevelClicked);

            if (_closePanelBackdropButton != null)
                _closePanelBackdropButton.onClick.RemoveListener(HandleClosePanelClicked);

            if (_presenter != null)
            {
                _presenter.OnNodeFocused -= HandleNodeFocused;
                _presenter.OnFocusCleared -= HideLevelPanel;
                _presenter.Dispose();
            }
        }

        private void HandleNodeFocused(MapNodeData node, MapNodeState state)
        {
            if (_navigationSent || node == null)
                return;

            if (_levelTitleText != null)
                _levelTitleText.text = string.IsNullOrWhiteSpace(node.DisplayName) ? node.NodeId : node.DisplayName;

            if (_playLevelButtonText != null)
                _playLevelButtonText.text = state == MapNodeState.Cleared ? _replayLabel : _playLabel;

            ShowLevelPanel();
        }

        private void HandlePlayLevelClicked()
        {
            if (_navigationSent || _presenter == null)
                return;

            if (_presenter.LaunchFocusedNode())
                _navigationSent = true;
        }

        private void HandleBackClicked()
        {
            if (_navigationSent)
                return;

            _navigationSent = true;
            EventBus.Publish(new SceneTransitionRequestedEvent
            {
                SceneName = GameScenes.TitleScreen,
                TransitionMode = SceneTransitionMode.Default
            });
        }

        private void HandleClosePanelClicked()
        {
            if (_navigationSent)
                return;

            _presenter?.ClearFocus();
        }

        private void ShowLevelPanel()
        {
            if (_levelInfoPanel == null)
                return;

            _panelTween?.Kill();
            bool wasActive = _levelInfoPanel.activeSelf;
            _levelInfoPanel.SetActive(true);

            Vector3 startScale = wasActive ? _panelBaseScale * 0.94f : _panelBaseScale * 0.85f;
            _levelInfoPanel.transform.localScale = startScale;
            _panelTween = _levelInfoPanel.transform
                .DOScale(_panelBaseScale, _panelPopDuration)
                .SetEase(Ease.OutBack);
        }

        private void HideLevelPanel()
        {
            if (_levelInfoPanel == null)
                return;

            _panelTween?.Kill();
            _levelInfoPanel.SetActive(false);
        }

        private MapRouteData ResolveRoute(string routeId)
        {
            if (!string.IsNullOrEmpty(routeId))
            {
                for (int i = 0; i < _routes.Count; i++)
                {
                    if (_routes[i] != null && _routes[i].RouteId == routeId)
                        return _routes[i];
                }
            }

            return _defaultRoute;
        }

        private bool TryGetDialogueRule(IRunStateReader runState, out MapDialogueRule matchingRule)
        {
            matchingRule = default;

            if (!GameServiceLocator.IsAvailable<IDialogueService>())
                return false;

            for (int i = 0; i < _dialogueRules.Count; i++)
            {
                MapDialogueRule rule = _dialogueRules[i];
                if (rule.NodeIndex != runState.CurrentNodeIndex)
                    continue;
                if (rule.RequireLastBattleWon && !runState.LastBattleWon)
                    continue;
                if (string.IsNullOrWhiteSpace(rule.YarnNodeName) || runState.HasSeenDialogue(rule.YarnNodeName))
                    continue;

                matchingRule = rule;
                return true;
            }

            return false;
        }

        private IEnumerator PlayDialogueDelayed(string nodeName, float delay, Action onComplete)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            if (GameServiceLocator.IsAvailable<IGameManager>())
                GameServiceLocator.Get<IGameManager>().MarkDialogueSeen(nodeName);

            if (GameServiceLocator.IsAvailable<IDialogueService>())
                GameServiceLocator.Get<IDialogueService>().PlayNode(nodeName, onComplete);
            else
                onComplete?.Invoke();
        }
    }
}