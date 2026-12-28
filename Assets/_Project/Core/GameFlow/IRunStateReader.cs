using System.Collections.Generic;

namespace Core.GameFlow
{
    public interface IRunStateReader
    {
        string CurrentRouteId { get; }
        int CurrentNodeIndex { get; }
        int ActiveNodeIndex { get; }
        string ActiveNodeId { get; }
        string ActiveEncounterId { get; }
        bool LastBattleWon { get; }
        IReadOnlyCollection<string> ClearedNodeIds { get; }
        IReadOnlyCollection<string> SeenDialogueNodes { get; }

        bool IsNodeCleared(string nodeId);

        bool HasSeenDialogue(string nodeId);
    }
}