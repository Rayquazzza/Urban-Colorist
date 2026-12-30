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
        private Action _pendingIntroReveal;
        private int _focusedNodeIndex = -1;
        private bool _selectionSent;

        public event Action<MapNodeData, MapNodeState> OnNodeFocused;
        public event Action OnFocusCleared;

        public MapPresenter(
            MapProgress progress,
            IReadOnlyList<MapNodeView> nodeViews,
            IReadOnlyList<MapPathSegment> pathSegments,
            PlayerSprayMarker sprayMarker,
            bool animateFromPrevious,
            float markerMoveDuration = 0.6f,
            bool moveMarkerToFirstNodeAfterIntro = true,
            bool deferIntroReveal = false)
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
                SetupIntroFromStart(deferIntroReveal);
            else
                SetupProgression();
        }

        public void PlayPendingIntroReveal()
        {
            Action reveal = _pendingIntroReveal;
            _pendingIntroReveal = null;
            reveal?.Invoke();
        }

        public bool LaunchFocusedNode()
        {
            if (_selectionSent || _focusedNodeIndex < 0)
                return false;

            if (!_progress.CanSelectNode(_focusedNodeIndex))
                return false;

            if (!_progress.TryGetNode(_focusedNodeIndex, out var node))
                return false;

            _selectionSent = true;
            EventBus.Publish(new MapNodeSelectedEvent
            {
                NodeIndex = _focusedNodeIndex,
                NodeId = node.NodeId,
                EncounterId = node.EncounterId
            });
            return true;
        }

        public void ClearFocus()
        {
            if (_focusedNodeIndex < 0)
                return;

            if (_nodesByIndex.TryGetValue(_focusedNodeIndex, out var prevView) && prevView != null)
                prevView.SetSelected(false);

            _focusedNodeIndex = -1;
            OnFocusCleared?.Invoke();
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

        private void SetupIntroFromStart(bool deferReveal)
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

            Vector3 firstWorldPos = GetNodeWorldCenter(firstNode);
            firstNode.PrepareHiddenForReveal();

            void RevealFirstNode()
            {
                firstNode.PlayRevealAsAvailable();
                if (_moveMarkerToFirstNodeAfterIntro)
                    _sprayMarker?.MoveTo(firstWorldPos, _markerMoveDuration);
            }

            void StartIntroReveal()
            {
                if (firstSegment != null)
                    firstSegment.PlayReveal(RevealFirstNode);
                else
                    RevealFirstNode();
            }

            if (deferReveal)
                _pendingIntroReveal = StartIntroReveal;
            else
                StartIntroReveal();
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

            if (_focusedNodeIndex != nodeIndex)
            {
                if (_nodesByIndex.TryGetValue(_focusedNodeIndex, out var prevView) && prevView != null)
                    prevView.SetSelected(false);

                _focusedNodeIndex = nodeIndex;

                if (_nodesByIndex.TryGetValue(nodeIndex, out var newView) && newView != null)
                    newView.SetSelected(true);
            }

            OnNodeFocused?.Invoke(node, _progress.GetNodeState(nodeIndex));
        }

        public void Dispose()
        {
            _pendingIntroReveal = null;
            _sprayMarker?.CancelAnimation();

            foreach (var view in _nodesByIndex.Values)
            {
                if (view != null)
                    view.OnClicked -= HandleNodeClicked;
            }

            _nodesByIndex.Clear();
            _focusedNodeIndex = -1;
        }
    }
}