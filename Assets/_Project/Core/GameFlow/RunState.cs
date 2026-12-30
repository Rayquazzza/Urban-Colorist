using System.Collections.Generic;

namespace Core.GameFlow
{
    public sealed class RunState : IRunStateReader
    {
        private readonly HashSet<string> _clearedNodeIds = new HashSet<string>();
        private readonly HashSet<string> _seenDialogueNodes = new HashSet<string>();

        public string CurrentRouteId { get; private set; }
        public int CurrentNodeIndex { get; private set; }
        public int ActiveNodeIndex { get; private set; } = -1;
        public string ActiveNodeId { get; private set; }
        public string ActiveEncounterId { get; private set; }
        public bool LastBattleWon { get; private set; }

        public IReadOnlyCollection<string> ClearedNodeIds => _clearedNodeIds;
        public IReadOnlyCollection<string> SeenDialogueNodes => _seenDialogueNodes;

        public bool IsNodeCleared(string nodeId)
        {
            return !string.IsNullOrEmpty(nodeId) && _clearedNodeIds.Contains(nodeId);
        }

        internal void StartNewRun(string routeId = null)
        {
            Reset();
            CurrentRouteId = routeId;
        }

        internal void BeginNode(int nodeIndex, string nodeId, string encounterId = null)
        {
            ActiveNodeIndex = nodeIndex;
            ActiveNodeId = nodeId;
            ActiveEncounterId = encounterId;
        }

        internal void CompleteActiveNode()
        {
            bool wasReplay = (ActiveNodeIndex >= 0 && ActiveNodeIndex < CurrentNodeIndex)
                || IsNodeCleared(ActiveNodeId);

            if (!string.IsNullOrEmpty(ActiveNodeId))
                _clearedNodeIds.Add(ActiveNodeId);

            if (ActiveNodeIndex >= 0 && ActiveNodeIndex >= CurrentNodeIndex)
                CurrentNodeIndex = ActiveNodeIndex + 1;

            if (wasReplay)
                LastBattleWon = false;

            ActiveNodeIndex = -1;
            ActiveNodeId = null;
            ActiveEncounterId = null;
        }

        internal void RecordBattleResult(bool playerWon)
        {
            LastBattleWon = playerWon;
        }

        public bool HasSeenDialogue(string nodeId)
        {
            return !string.IsNullOrEmpty(nodeId) && _seenDialogueNodes.Contains(nodeId);
        }

        internal void MarkDialogueSeen(string nodeId)
        {
            if (!string.IsNullOrEmpty(nodeId))
                _seenDialogueNodes.Add(nodeId);
        }

        internal void Reset()
        {
            _clearedNodeIds.Clear();
            _seenDialogueNodes.Clear();
            CurrentRouteId = null;
            CurrentNodeIndex = 0;
            ActiveNodeIndex = -1;
            ActiveNodeId = null;
            ActiveEncounterId = null;
            LastBattleWon = false;            
        }

        internal void LoadFrom(string routeId, int currentNodeIndex, IEnumerable<string> clearedNodeIds, IEnumerable<string> seenDialogueNodes)
        {
            Reset();
            CurrentRouteId = routeId;
            CurrentNodeIndex = currentNodeIndex < 0 ? 0 : currentNodeIndex;

            if (clearedNodeIds != null)
            {
                foreach (string id in clearedNodeIds)
                {
                    if (!string.IsNullOrEmpty(id))
                        _clearedNodeIds.Add(id);
                }
            }

            if (seenDialogueNodes != null)
            {
                foreach (string id in seenDialogueNodes)
                {
                    if (!string.IsNullOrEmpty(id))
                        _seenDialogueNodes.Add(id);
                }
            }
        }
    }
}