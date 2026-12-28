using System;
using System.Collections.Generic;

namespace Core.GameFlow
{
    public interface IGameManager
    {
        IRunStateReader RunState { get; }
        event Action<IRunStateReader> OnRunStateChanged;

        void StartNewRun(string routeId = null);
        void BeginNode(int nodeIndex, string nodeId, string encounterId = null);
        void CompleteActiveNode();
        void RecordBattleResult(bool playerWon);
        void ResetRun();
        void MarkDialogueSeen(string nodeId);
        void LoadRunState(string routeId, int currentNodeIndex, IEnumerable<string> clearedNodeIds, IEnumerable<string> seenDialogueNodes);
    }
}