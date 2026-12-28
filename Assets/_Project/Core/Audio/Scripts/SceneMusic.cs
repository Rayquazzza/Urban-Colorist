using Core.Audio;
using UnityEngine;
using Core.ServiceLocator;

public sealed class SceneMusic : MonoBehaviour
{
    [SerializeField] private AudioCue musicCue;
    private IAudioService _audio;

    private void Start()
    {
        _audio = GameServiceLocator.Get<IAudioService>();

        if (musicCue != null && _audio != null)
            _audio.PlayMusic(musicCue);
    }
}