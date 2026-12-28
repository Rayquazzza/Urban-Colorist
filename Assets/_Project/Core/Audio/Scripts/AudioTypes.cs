using System;


namespace Core.Audio
{
    /// <summary>
    /// Les "tracks" logiques du jeu. Chacune correspond à un bus FMOD (chemins configurables dans FMODAudioManager).
    /// </summary>
    public enum AudioBus
    {
        Master,
        Music,
        Sfx,
        Ui
    }

    /// <summary>
    /// Référence opaque vers un son en cours de lecture.
    /// Le reste du jeu ne manipule jamais d'EventInstance FMOD directement : uniquement ce handle.
    /// </summary>
    public readonly struct AudioHandle : IEquatable<AudioHandle>
    {
        public static readonly AudioHandle Invalid = new AudioHandle(0);

        public readonly int Id;

        public AudioHandle(int id) { Id = id; }

        public bool IsValid => Id != 0;

        public bool Equals(AudioHandle other) => Id == other.Id;
        public override bool Equals(object obj) => obj is AudioHandle other && Equals(other);
        public override int GetHashCode() => Id;
        public static bool operator ==(AudioHandle a, AudioHandle b) => a.Id == b.Id;
        public static bool operator !=(AudioHandle a, AudioHandle b) => a.Id != b.Id;
    }
}
