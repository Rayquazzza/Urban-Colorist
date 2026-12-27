using System.Collections.Generic;
using Core.GameFlow;
using Core.ServiceLocator;
using UnityEngine;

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
                _markerMoveDuration);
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
    }
}