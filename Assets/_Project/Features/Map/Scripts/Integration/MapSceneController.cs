using Core.Dialogue;
using Core.GameFlow;
using Core.ServiceLocator;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

        [Header("Data")]
        [SerializeField] private MapRouteData _defaultRoute;
        [SerializeField] private List<MapRouteData> _routes = new List<MapRouteData>();

        [Header("Animation")]
        [SerializeField] private float _markerMoveDuration = 0.6f;
        [SerializeField] private bool _moveMarkerToFirstNodeAfterIntro = true;

        [Header("Dialogue")]
        [SerializeField] private List<MapDialogueRule> _dialogueRules = new List<MapDialogueRule>();

        private MapPresenter _presenter;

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

            _presenter = new MapPresenter(
                progress,
                _nodes,
                _pathSegments,
                _sprayMarker,
                animateFromPrevious,
                _markerMoveDuration,
                _moveMarkerToFirstNodeAfterIntro);
            TryPlayMapDialogue(runState, animateFromPrevious);
        }

        private void OnDestroy()
        {
            _presenter?.Dispose();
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

        private void TryPlayMapDialogue(IRunStateReader runState, bool animateFromPrevious)
        {
            if (!GameServiceLocator.IsAvailable<IDialogueService>())
                return;

            for (int i = 0; i < _dialogueRules.Count; i++)
            {
                MapDialogueRule rule = _dialogueRules[i];
                if (rule.NodeIndex != runState.CurrentNodeIndex)
                    continue;
                if (rule.RequireLastBattleWon && !runState.LastBattleWon)
                    continue;
                if (string.IsNullOrWhiteSpace(rule.YarnNodeName) || runState.HasSeenDialogue(rule.YarnNodeName))
                    continue;

                StartCoroutine(PlayDialogueDelayed(rule.YarnNodeName, animateFromPrevious ? _markerMoveDuration : 0f));
                return;
            }
        }

        private IEnumerator PlayDialogueDelayed(string nodeName, float delay)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            if (GameServiceLocator.IsAvailable<IGameManager>())
                GameServiceLocator.Get<IGameManager>().MarkDialogueSeen(nodeName);

            if (GameServiceLocator.IsAvailable<IDialogueService>())
                GameServiceLocator.Get<IDialogueService>().PlayNode(nodeName);
        }
    }
}