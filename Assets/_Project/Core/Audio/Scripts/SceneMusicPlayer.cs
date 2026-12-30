using Core.ServiceLocator;
using UnityEngine;

namespace Core.Audio
{
    public sealed class SceneMusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioCue _musicCue;
        [Tooltip("Si coché et qu'aucune fiche n'est assignée, coupe la musique précédente en arrivant sur la scène.")]
        [SerializeField] private bool _stopIfEmpty;

        private void Start()
        {
            if (!GameServiceLocator.IsAvailable<IAudioService>())
                return;

            IAudioService audio = GameServiceLocator.Get<IAudioService>();

            if (_musicCue == null)
            {
                if (_stopIfEmpty)
                    audio.StopMusic(fadeOut: true);

                return;
            }

            audio.PlayMusic(_musicCue);
        }
    }
}