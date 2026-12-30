using FMODUnity;
using UnityEngine;

namespace Core.Audio
{
    /// <summary>
    /// Une "fiche son" : un asset éditable qui dit quel event FMOD jouer et comment.
    /// </summary>
    [CreateAssetMenu(menuName = "Audio/Audio Cue", fileName = "Cue_")]
    public class AudioCue : ScriptableObject
    {
        [Tooltip("L'event FMOD à jouer")]
        public EventReference Event;

        [Tooltip("Si coché, le son survit aux changements de scène")]
        public bool Persistent;
    }
}
