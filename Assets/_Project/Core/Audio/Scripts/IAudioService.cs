using FMODUnity;
using UnityEngine;

namespace Core.Audio
{
    /// <summary>
    /// Point d'entrée unique pour tout l'audio du jeu.
    /// Récupération : GameServiceLocator.Get&lt;IAudioService&gt;()
    /// </summary>
    public interface IAudioService
    {
        // ───────────── One-shots (fire and forget) ─────────────

        /// <summary>Joue un son court à une position du monde. Pas de handle : on ne peut pas l'arrêter.</summary>
        void PlayOneShot(EventReference sound, Vector3 position = default);

        /// <summary>Joue un son court qui suit un GameObject pendant sa lecture.</summary>
        void PlayOneShotAttached(EventReference sound, GameObject target);

        /// <summary>Variante par chemin FMOD, ex : "event:/SFX/Footstep". Pour les sons choisis dynamiquement.</summary>
        void PlayOneShot(string eventPath, Vector3 position = default);
        void PlayOneShotAttached(string eventPath, GameObject target);

        // ───────────── Variantes par fiche (AudioCue) : la voie recommandée en équipe ─────────────

        void PlayOneShot(AudioCue cue, Vector3 position = default);
        void PlayOneShotAttached(AudioCue cue, GameObject target);

        /// <summary>La persistance est lue dans la fiche, pas passée en paramètre.</summary>
        AudioHandle Play(AudioCue cue, Transform followTarget = null);
        AudioHandle PlayMusic(AudioCue cue);

        // ───────────── Sons contrôlables (loops, ambiances, snapshots...) ─────────────

        /// <summary>
        /// Démarre un event et renvoie un handle pour le contrôler ensuite.
        /// Fonctionne aussi pour les snapshots FMOD (ce sont des events).
        /// Si persistent = false, le son est coupé au prochain changement de scène.
        /// </summary>
        AudioHandle Play(EventReference sound, Transform followTarget = null, bool persistent = false);

        /// <summary>Variante par chemin FMOD. Renvoie AudioHandle.Invalid si le chemin est introuvable.</summary>
        AudioHandle Play(string eventPath, Transform followTarget = null, bool persistent = false);

        void Stop(AudioHandle handle, bool fadeOut = true);
        void Pause(AudioHandle handle, bool paused);
        bool IsPlaying(AudioHandle handle);

        /// <summary>Paramètre local (propre à cette instance).</summary>
        void SetParameter(AudioHandle handle, string parameterName, float value);

        /// <summary>Coupe tous les sons trackés. Par défaut, épargne les persistants (musique...).</summary>
        void StopAll(bool includePersistent = false, bool fadeOut = true);

        // ───────────── Musique (une seule à la fois) ─────────────

        /// <summary>Lance une musique. Remplace l'actuelle avec fade. Ne relance pas si c'est déjà la même.</summary>
        AudioHandle PlayMusic(EventReference music);
        void StopMusic(bool fadeOut = true);

        // ───────────── Paramètres globaux FMOD ─────────────

        void SetGlobalParameter(string parameterName, float value);
        float GetGlobalParameter(string parameterName);

        // ───────────── Bus (volume / mute / pause) ─────────────

        /// <summary>Volume linéaire entre 0 et 1 (pas de conversion dB à gérer, FMOD s'en charge).</summary>
        void SetBusVolume(AudioBus bus, float volume);
        float GetBusVolume(AudioBus bus);

        void SetBusMuted(AudioBus bus, bool muted);
        bool IsBusMuted(AudioBus bus);

        void PauseBus(AudioBus bus, bool paused);

        // ───────────── Sauvegarde des réglages ─────────────

        void SaveSettings();
        void LoadSettings();
    }
}
