using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Features.Battle
{
    [CreateAssetMenu(menuName = "Urban Colorist/Battle/Level Database", fileName = "LevelDatabase")]
    public sealed class LevelDatabase : ScriptableObject, ILevelCatalog
    {
        [SerializeField, ListDrawerSettings(ShowIndexLabels = false, DraggableItems = true)]
        private List<LevelData> _levels = new List<LevelData>();

        private Dictionary<string, LevelData> _lookup;

        public IReadOnlyList<LevelData> Levels => _levels;

        private void OnEnable()
        {
            RebuildLookup();
        }

        public bool TryGetLevel(string encounterId, out LevelData level)
        {
            level = null;
            if (string.IsNullOrWhiteSpace(encounterId))
                return false;

            if (_lookup == null)
                RebuildLookup();

            return _lookup.TryGetValue(encounterId, out level);
        }

        public void RebuildLookup()
        {
            _lookup = new Dictionary<string, LevelData>(StringComparer.Ordinal);

            for (int i = 0; i < _levels.Count; i++)
            {
                LevelData data = _levels[i];
                if (data == null || string.IsNullOrWhiteSpace(data.EncounterId))
                    continue;

                if (!_lookup.TryAdd(data.EncounterId, data))
                    Debug.LogWarning($"[LevelDatabase] Doublon d'EncounterId '{data.EncounterId}' sur '{data.name}'.");
            }
        }

#if UNITY_EDITOR
        public void AddIfMissing(LevelData level)
        {
            if (level == null || _levels.Contains(level))
                return;

            _levels.Add(level);
            RebuildLookup();
            UnityEditor.EditorUtility.SetDirty(this);
        }

        public void Remove(LevelData level)
        {
            if (level == null)
                return;

            if (_levels.Remove(level))
            {
                RebuildLookup();
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }

        [Button("Scanner tous les LevelData du projet", ButtonSizes.Medium)]
        private void RefreshFromProject()
        {
            _levels.Clear();
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:LevelData");

            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (level != null)
                    _levels.Add(level);
            }

            _levels.Sort((a, b) => string.Compare(a.EncounterId, b.EncounterId, StringComparison.Ordinal));
            RebuildLookup();
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
        }
#endif
    }

}
