using System;
using Core.GameFlow;

namespace Features.Map
{
    public sealed class MapProgress
    {
        private readonly IRunStateReader _runState;

        public MapRouteData Route { get; }
        public int NodeCount => Route.Nodes?.Count ?? 0;

        public bool HasStartNode =>
            NodeCount > 0 && TryGetNode(0, out var first) && first.NodeType == MapNodeType.Start;

        public bool IsEnteringFromStart =>
            HasStartNode && NodeCount > 1 && _runState.CurrentNodeIndex == 0;

        public int CurrentIndex
        {
            get
            {
                if (IsEnteringFromStart)
                    return 1;

                return Math.Clamp(_runState.CurrentNodeIndex, 0, NodeCount);
            }
        }

        public bool IsRouteCompleted => NodeCount > 0 && _runState.CurrentNodeIndex >= NodeCount;

        public MapProgress(MapRouteData route, IRunStateReader runState)
        {
            Route = route ?? throw new ArgumentNullException(nameof(route));
            _runState = runState ?? throw new ArgumentNullException(nameof(runState));
        }

        public MapNodeState GetNodeState(int index)
        {
            if (!TryGetNode(index, out var node))
                return MapNodeState.Locked;

            if (HasStartNode && index == 0)
                return MapNodeState.Cleared;

            if (_runState.IsNodeCleared(node.NodeId) || index < CurrentIndex)
                return MapNodeState.Cleared;

            if (index == CurrentIndex)
                return MapNodeState.Available;

            return MapNodeState.Locked;
        }

        public bool CanSelectNode(int index)
        {
            if (!TryGetNode(index, out var node) || node.NodeType == MapNodeType.Start)
                return false;

            MapNodeState state = GetNodeState(index);
            return state == MapNodeState.Available || state == MapNodeState.Cleared;
        }

        public bool TryGetNode(int index, out MapNodeData node)
        {
            if (index < 0 || index >= NodeCount || Route.Nodes[index] == null)
            {
                node = null;
                return false;
            }

            node = Route.Nodes[index];
            return true;
        }

        public int GetMarkerAnchorIndex()
        {
            if (NodeCount == 0) return -1;
            return IsRouteCompleted ? NodeCount - 1 : CurrentIndex;
        }
    }
}