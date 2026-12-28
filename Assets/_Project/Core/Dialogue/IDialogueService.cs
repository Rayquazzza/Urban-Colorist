using System;

namespace Core.Dialogue
{
    public interface IDialogueService
    {
        bool IsPlaying { get; }
        void PlayNode(string nodeName, Action onComplete = null);
        void Stop();
    }
}