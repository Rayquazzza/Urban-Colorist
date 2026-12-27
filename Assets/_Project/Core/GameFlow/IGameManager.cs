using System;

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
    }
}