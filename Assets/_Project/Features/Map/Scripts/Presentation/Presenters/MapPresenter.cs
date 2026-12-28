using System;
using System.Collections.Generic;
using Core.Events;
using Core.GameFlow;
using UnityEngine;

namespace Features.Map
{
    public sealed class MapPresenter : IDisposable
    {
        private readonly MapProgress _progress;
        private readonly IReadOnlyList<MapNodeView> _nodeViews;
        private readonly IReadOnlyList<MapPathSegment> _pathSegments;
        private readonly PlayerSprayMarker _sprayMarker;
        private readonly bool _animateFromPrevious;
        private readonly float _markerMoveDuration;
        private readonly bool _moveMarkerToFirstNodeAfterIntro;

        private readonly Dictionary<int, MapNodeView> _nodesByIndex = new Dictionary<int, MapNodeView>();
        private bool _selectionSent;

        public MapPresenter(
            MapProgress progress,
            IReadOnlyList<MapNodeView> nodeViews,
            IReadOnlyList<MapPathSegment> pathSegments,
            PlayerSprayMarker sprayMarker,
            bool animateFromPrevious,
            float markerMoveDuration = 0.6f,
            bool moveMarkerToFirstNodeAfterIntro = true)
        {
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _nodeViews = nodeViews ?? Array.Empty<MapNodeView>();
            _pathSegments = pathSegments ?? Array.Empty<MapPathSegment>();
            _sprayMarker = sprayMarker;
            _animateFromPrevious = animateFromPrevious;
            _markerMoveDuration = markerMoveDuration;
            _moveMarkerToFirstNodeAfterIntro = moveMarkerToFirstNodeAfterIntro;

            BindNodes();

            if (_progress.IsEnteringFromStart)
                SetupIntroFromStart();
            else
                SetupProgression();
        }

        private void BindNodes()
        {
            for (int i = 0; i < _nodeViews.Count; i++)
            {
                MapNodeView view = _nodeViews[i];
                if (view == null) continue;

                if (!_progress.TryGetNode(view.NodeIndex, out var data))
                {
                    Debug.LogWarning($"[MapPresenter] '{view.name}' : NodeIndex {view.NodeIndex} absent de la route '{_progress.Route.RouteId}'.");
                    view.gameObject.SetActive(false);
                    continue;
                }

                if (!_nodesByIndex.TryAdd(view.NodeIndex, view))
                {
                    Debug.LogWarning($"[MapPresenter] Doublon de NodeIndex {view.NodeIndex} sur '{view.name}'.");
                    continue;
                }

                view.gameObject.SetActive(true);
                view.Bind(data);
                view.SetState(_progress.GetNodeState(view.NodeIndex));
                view.OnClicked += HandleNodeClicked;
            }
        }

        private void SetupIntroFromStart()
        {
            MapPathSegment firstSegment = null;
            for (int i = 0; i < _pathSegments.Count; i++)
            {
                MapPathSegment segment = _pathSegments[i];
                if (segment == null) continue;

                segment.SetInstant(false);
                if (segment.FromNodeIndex == 0)
                    firstSegment = segment;
            }

            bool hasStart = _nodesByIndex.TryGetValue(0, out var startNode);
            bool hasFirst = _nodesByIndex.TryGetValue(1, out var firstNode);

            if (hasStart)
                _sprayMarker?.SnapTo(GetNodeWorldCenter(startNode));

            if (!hasFirst)
                return;

            // Capturé avant de passer localScale à 0 (utile si le pivot n'est pas centré)
            Vector3 firstWorldPos = GetNodeWorldCenter(firstNode);
            firstNode.PrepareHiddenForReveal();

            // TODO Yarn Spinner : lancer le dialogue d'intro avant d'appeler RevealFirstNode()
            void RevealFirstNode()
            {
                firstNode.PlayRevealAsAvailable();
                if (_moveMarkerToFirstNodeAfterIntro)
                    _sprayMarker?.MoveTo(firstWorldPos, _markerMoveDuration);
            }

            if (firstSegment != null)
                firstSegment.PlayReveal(RevealFirstNode);
            else
                RevealFirstNode();
        }

        private void SetupProgression()
        {
            int targetIndex = _progress.GetMarkerAnchorIndex();
            bool shouldAnimate = _animateFromPrevious && !_progress.IsRouteCompleted && targetIndex > 0;

            MapPathSegment segmentToReveal = null;

            for (int i = 0; i < _pathSegments.Count; i++)
            {
                MapPathSegment segment = _pathSegments[i];
                if (segment == null) continue;

                if (shouldAnimate)
                {
                    if (segment.FromNodeIndex < targetIndex - 1)
                        segment.SetInstant(true);
                    else if (segment.FromNodeIndex == targetIndex - 1)
                        segmentToReveal = segment;
                    else
                        segment.SetInstant(false);
                }
                else
                {
                    segment.SetInstant(segment.FromNodeIndex < targetIndex);
                }
            }

            if (!_nodesByIndex.TryGetValue(targetIndex, out var targetNode))
                return;

            Vector3 targetWorldPos = GetNodeWorldCenter(targetNode);

            if (!shouldAnimate)
            {
                _sprayMarker?.SnapTo(targetWorldPos);
                return;
            }

            if (_nodesByIndex.TryGetValue(targetIndex - 1, out var previousNode))
                _sprayMarker?.SnapTo(GetNodeWorldCenter(previousNode));

            targetNode.PrepareHiddenForReveal();

            void RevealTargetNode()
            {
                targetNode.PlayRevealAsAvailable();
                _sprayMarker?.MoveTo(targetWorldPos, _markerMoveDuration);
            }

            if (segmentToReveal != null)
                segmentToReveal.PlayReveal(RevealTargetNode);
            else
                RevealTargetNode();
        }

        private static Vector3 GetNodeWorldCenter(MapNodeView nodeView)
        {
            RectTransform rt = nodeView.RectTransform;
            return rt.TransformPoint(rt.rect.center);
        }

        private void HandleNodeClicked(int nodeIndex)
        {
            if (_selectionSent) return;
            if (!_progress.CanSelectNode(nodeIndex)) return;
            if (!_progress.TryGetNode(nodeIndex, out var node)) return;

            _selectionSent = true;
            EventBus.Publish(new MapNodeSelectedEvent
            {
                NodeIndex = nodeIndex,
                NodeId = node.NodeId,
                EncounterId = node.EncounterId
            });
        }

        public void Dispose()
        {
            _sprayMarker?.CancelAnimation();

            foreach (var view in _nodesByIndex.Values)
            {
                if (view != null)
                    view.OnClicked -= HandleNodeClicked;
            }

            _nodesByIndex.Clear();
        }
    }
}