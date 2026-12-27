using System;
using Core.ServiceLocator;
using UnityEngine;

namespace Core.GameFlow
{
    public sealed class GameManager : MonoBehaviour, IGameManager
    {
        private RunState _runState;
        private bool _isOwner;

        public IRunStateReader RunState => _runState;
        public event Action<IRunStateReader> OnRunStateChanged;

        private void Awake()
        {
            if (GameServiceLocator.IsAvailable<IGameManager>())
            {
                Destroy(gameObject);
                return;
            }

            _isOwner = true;
            DontDestroyOnLoad(gameObject);

            _runState = new RunState();
            GameServiceLocator.Register<IGameManager>(
                this,
                GameServiceLocator.ServiceLifecycle.Persistent,
                debugName: nameof(GameManager));
        }

        private void OnDestroy()
        {
            if (!_isOwner) return;

            GameServiceLocator.Unregister<IGameManager>();
        }

        public void StartNewRun(string routeId = null)
        {
            _runState.StartNewRun(routeId);
            OnRunStateChanged?.Invoke(_runState);
        }

        public void BeginNode(int nodeIndex, string nodeId, string encounterId = null)
        {
            _runState.BeginNode(nodeIndex, nodeId, encounterId);
            OnRunStateChanged?.Invoke(_runState);
        }

        public void CompleteActiveNode()
        {
            _runState.CompleteActiveNode();
            OnRunStateChanged?.Invoke(_runState);
        }

        public void RecordBattleResult(bool playerWon)
        {
            _runState.RecordBattleResult(playerWon);
            OnRunStateChanged?.Invoke(_runState);
        }

        public void ResetRun()
        {
            _runState.Reset();
            OnRunStateChanged?.Invoke(_runState);
        }
    }
}