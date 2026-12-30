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

        private bool _hasResolved;

        public LevelData CurrentLevel { get; private set; }

        public LevelData ResolveCurrentLevel()
        {
            if (_hasResolved)
                return CurrentLevel;

            _hasResolved = true;
#if UNITY_EDITOR
            string debugAssetPath = UnityEditor.EditorPrefs.GetString(LevelData.DebugLevelAssetPathPrefKey, string.Empty);
            if (!string.IsNullOrEmpty(debugAssetPath))
            {
                UnityEditor.EditorPrefs.DeleteKey(LevelData.DebugLevelAssetPathPrefKey);
                LevelData debugLevel = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelData>(debugAssetPath);
                if (debugLevel != null)
                {
                    CurrentLevel = debugLevel;
                    return CurrentLevel;
                }
            }
#endif

            if (_levelDatabase != null && GameServiceLocator.IsAvailable<IGameManager>())
            {
                string encounterId = GameServiceLocator.Get<IGameManager>().RunState.ActiveEncounterId;
                if (_levelDatabase.TryGetLevel(encounterId, out LevelData level))
                {
                    CurrentLevel = level;
                    return CurrentLevel;
                }

                Debug.LogWarning($"[BattleLevelResolver] EncounterId '{encounterId}' introuvable, fallback debug utilisé.");
            }

            CurrentLevel = _debugFallbackLevel;
            return CurrentLevel;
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
        }
    }
}