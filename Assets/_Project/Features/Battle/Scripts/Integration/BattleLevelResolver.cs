using Core.Audio;
using Core.GameFlow;
using Core.ServiceLocator;
using UnityEngine;

namespace Features.Battle
{
    public sealed class BattleLevelResolver : MonoBehaviour
    {
        [SerializeField] private LevelDatabase _levelDatabase;
        [SerializeField] private LevelData _debugFallbackLevel;

        public LevelData ResolveCurrentLevel()
        {
            if (_levelDatabase != null && GameServiceLocator.IsAvailable<IGameManager>())
            {
                string encounterId = GameServiceLocator.Get<IGameManager>().RunState.ActiveEncounterId;
                if (_levelDatabase.TryGetLevel(encounterId, out LevelData level))
                    return level;

                Debug.LogWarning($"[BattleLevelResolver] EncounterId '{encounterId}' introuvable, fallback debug utilisé.");
            }

            return _debugFallbackLevel;
        }

        private void Awake()
        {
            LevelData level = ResolveCurrentLevel();
            if (level == null)
            {
                Debug.LogError("[BattleLevelResolver] Aucun LevelData résolu.");
                return;
            }

            if (level.MusicCue != null && GameServiceLocator.IsAvailable<IAudioService>())
                GameServiceLocator.Get<IAudioService>().PlayMusic(level.MusicCue);

            // Injecte ici level.Player, level.Enemies et level.ArenaPrefab
            // dans tes spawners / systèmes Battle existants.
        }
    }
}