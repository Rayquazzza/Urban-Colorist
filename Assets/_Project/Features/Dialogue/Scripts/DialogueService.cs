using System;
using System.Threading;
using Core.Dialogue;
using Core.ServiceLocator;
using UnityEngine;
using Yarn.Unity;

namespace Features.Dialogue
{
    [RequireComponent(typeof(DialogueRunner))]
    public sealed class DialogueService : MonoBehaviour, IDialogueService
    {
        private DialogueRunner _runner;
        private CancellationTokenSource _cts;
        private Action _onComplete;

        public bool IsPlaying => _runner != null && _runner.IsDialogueRunning;

        private void Awake()
        {
            _runner = GetComponent<DialogueRunner>();

            GameServiceLocator.Register<IDialogueService>(
                this,
                GameServiceLocator.ServiceLifecycle.SceneScoped,
                debugName: nameof(DialogueService));
        }

        private void OnDestroy()
        {
            CancelCurrent();
            GameServiceLocator.Unregister<IDialogueService>();
        }

        public void PlayNode(string nodeName, Action onComplete = null)
        {
            if (string.IsNullOrWhiteSpace(nodeName))
            {
                onComplete?.Invoke();
                return;
            }

            if (_runner == null || _runner.YarnProject == null)
            {
                Debug.LogWarning($"[DialogueService] YarnProject absent — nœud '{nodeName}' ignoré.");
                onComplete?.Invoke();
                return;
            }

            _ = PlayNodeInternalAsync(nodeName.Trim(), onComplete);
        }

        public void Stop()
        {
            CancelCurrent();
            if (_runner != null && _runner.IsDialogueRunning)
                _runner.Stop();
        }

        private async YarnTask PlayNodeInternalAsync(string nodeName, Action onComplete)
        {
            // Arrête proprement un éventuel dialogue en cours avant d'en lancer un nouveau
            if (_runner.IsDialogueRunning)
            {
                CancelCurrent();
                await _runner.Stop();
            }

            _cts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            CancellationToken token = _cts.Token;
            _onComplete = onComplete;

            try
            {
                await _runner.RunDialogue(nodeName, token);

                if (!token.IsCancellationRequested)
                {
                    Action callback = _onComplete;
                    _onComplete = null;
                    callback?.Invoke();
                }
            }
            finally
            {
                if (_cts != null && _cts.Token == token)
                {
                    _cts.Dispose();
                    _cts = null;
                }
            }
        }

        private void CancelCurrent()
        {
            _onComplete = null;
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }
        }
    }
}