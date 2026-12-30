using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Core.GameFlow;
using Core.ServiceLocator;
using UnityEngine;

namespace Core.Save
{
    public sealed class SaveManager : MonoBehaviour, ISaveService
    {
        public const string DefaultFolderName = "Saves";
        public const string DefaultFileName = "save.json";

        [Header("Storage")]
        [SerializeField] private string _folderName = DefaultFolderName;
        [SerializeField] private string _fileName = DefaultFileName;

        [Header("Editor Testing")]
        [Tooltip("Si coché, supprime la sauvegarde à chaque sortie du mode Play (sans effet en build).")]
        [SerializeField] private bool _deleteSaveOnExitPlay;

        private bool _isOwner;

        public string SaveFolderPath => Path.Combine(Application.persistentDataPath, _folderName);
        public string SaveFilePath => Path.Combine(SaveFolderPath, _fileName);
        public bool HasSave => File.Exists(SaveFilePath);

        public event Action OnSaveChanged;

        private void Awake()
        {
            if (GameServiceLocator.IsAvailable<ISaveService>())
            {
                Destroy(gameObject);
                return;
            }

            _isOwner = true;
            DontDestroyOnLoad(gameObject);

            GameServiceLocator.Register<ISaveService>(
                this,
                GameServiceLocator.ServiceLifecycle.Persistent,
                debugName: nameof(SaveManager));
        }

        private void OnDestroy()
        {
            if (!_isOwner) return;
            GameServiceLocator.Unregister<ISaveService>();
        }

#if UNITY_EDITOR
        private void OnApplicationQuit()
        {
            if (_isOwner && _deleteSaveOnExitPlay)
                DeleteSave();
        }
#endif

        public void Save(GameSaveData data)
        {
            if (data == null)
            {
                Debug.LogError("[SaveManager] Impossible de sauvegarder des données nulles.");
                return;
            }

            string tempPath = SaveFilePath + ".tmp";

            try
            {
                if (!Directory.Exists(SaveFolderPath))
                    Directory.CreateDirectory(SaveFolderPath);

                if (string.IsNullOrEmpty(data.SavedAtUtc))
                    data.SavedAtUtc = DateTime.UtcNow.ToString("o");

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(tempPath, json, Encoding.UTF8);

                if (File.Exists(SaveFilePath))
                    File.Replace(tempPath, SaveFilePath, null);
                else
                    File.Move(tempPath, SaveFilePath);

                Debug.Log($"[SaveManager] Progression sauvegardée : {SaveFilePath}");
                OnSaveChanged?.Invoke();
            }
            catch (Exception ex)
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);

                Debug.LogError($"[SaveManager] Erreur lors de la sauvegarde : {ex.Message}");
            }
        }

        public GameSaveData Load()
        {
            if (!File.Exists(SaveFilePath))
                return null;

            try
            {
                string json = File.ReadAllText(SaveFilePath, Encoding.UTF8);
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);

                if (data == null || data.Version <= 0)
                {
                    Debug.LogWarning("[SaveManager] Fichier de sauvegarde invalide ou vide.");
                    return null;
                }

                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Erreur lors du chargement : {ex.Message}");
                return null;
            }
        }

        public bool SaveProgress()
        {
            if (!GameServiceLocator.IsAvailable<IGameManager>())
            {
                Debug.LogWarning("[SaveManager] IGameManager absent — sauvegarde ignorée.");
                return false;
            }

            IRunStateReader runState = GameServiceLocator.Get<IGameManager>().RunState;
            var data = new GameSaveData
            {
                Version = 1,
                SavedAtUtc = DateTime.UtcNow.ToString("o"),
                CurrentRouteId = runState.CurrentRouteId,
                CurrentNodeIndex = runState.CurrentNodeIndex,
                ClearedNodeIds = new List<string>(runState.ClearedNodeIds),
                SeenDialogueNodes = new List<string>(runState.SeenDialogueNodes)
            };

            Save(data);
            return true;
        }

        public bool LoadProgress()
        {
            if (!GameServiceLocator.IsAvailable<IGameManager>())
            {
                Debug.LogWarning("[SaveManager] IGameManager absent — chargement ignoré.");
                return false;
            }

            GameSaveData data = Load();
            if (data == null)
                return false;

            GameServiceLocator.Get<IGameManager>().LoadRunState(
                data.CurrentRouteId,
                data.CurrentNodeIndex,
                data.ClearedNodeIds,
                data.SeenDialogueNodes);

            Debug.Log($"[SaveManager] Progression chargée (nodeIndex={data.CurrentNodeIndex}).");
            return true;
        }

        public void DeleteSave()
        {
            string tempPath = SaveFilePath + ".tmp";
            bool deleted = false;

            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                    deleted = true;
                }

                if (File.Exists(tempPath))
                    File.Delete(tempPath);

                if (deleted)
                    Debug.Log($"[SaveManager] Sauvegarde supprimée : {SaveFilePath}");

                OnSaveChanged?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Erreur lors de la suppression : {ex.Message}");
            }
        }

        // ───────────── Raccourcis rapides (clic droit sur le composant) ─────────────

        [ContextMenu("Save Current Progress")]
        private void ContextSave()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[SaveManager] Lance le mode Play pour sauvegarder la progression.");
                return;
            }
            SaveProgress();
        }

        [ContextMenu("Load Progress")]
        private void ContextLoad()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[SaveManager] Lance le mode Play pour charger la progression.");
                return;
            }
            LoadProgress();
        }

        [ContextMenu("Delete Save")]
        private void ContextDelete() => DeleteSave();

#if UNITY_EDITOR
        [ContextMenu("Open Save Folder")]
        private void ContextOpenFolder()
        {
            string target = Directory.Exists(SaveFolderPath) ? SaveFolderPath : Application.persistentDataPath;
            UnityEditor.EditorUtility.RevealInFinder(target);
        }
#endif
    }
}