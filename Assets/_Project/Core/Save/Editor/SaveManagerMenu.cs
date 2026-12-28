#if UNITY_EDITOR
using System.IO;
using Core.ServiceLocator;
using UnityEditor;
using UnityEngine;

namespace Core.Save.Editor
{
    public static class SaveManagerMenu
    {
        private static string DefaultFolderPath =>
            Path.Combine(Application.persistentDataPath, SaveManager.DefaultFolderName);

        private static string DefaultFilePath =>
            Path.Combine(DefaultFolderPath, SaveManager.DefaultFileName);

        [MenuItem("Tools/Urban Colorist/Save/Sauvegarder maintenant", priority = 1)]
        public static void SaveNow()
        {
            if (GameServiceLocator.IsAvailable<ISaveService>())
                GameServiceLocator.Get<ISaveService>().SaveProgress();
        }

        [MenuItem("Tools/Urban Colorist/Save/Sauvegarder maintenant", validate = true)]
        private static bool ValidateSaveNow() =>
            Application.isPlaying && GameServiceLocator.IsAvailable<ISaveService>();

        [MenuItem("Tools/Urban Colorist/Save/Charger la sauvegarde", priority = 2)]
        public static void LoadNow()
        {
            if (GameServiceLocator.IsAvailable<ISaveService>())
                GameServiceLocator.Get<ISaveService>().LoadProgress();
        }

        [MenuItem("Tools/Urban Colorist/Save/Charger la sauvegarde", validate = true)]
        private static bool ValidateLoadNow() =>
            Application.isPlaying
            && GameServiceLocator.IsAvailable<ISaveService>()
            && GameServiceLocator.Get<ISaveService>().HasSave;

        [MenuItem("Tools/Urban Colorist/Save/Supprimer la sauvegarde", priority = 20)]
        public static void DeleteSave()
        {
            if (Application.isPlaying && GameServiceLocator.IsAvailable<ISaveService>())
            {
                GameServiceLocator.Get<ISaveService>().DeleteSave();
                return;
            }

            SaveManager sceneManager = Object.FindFirstObjectByType<SaveManager>();
            if (sceneManager != null)
            {
                sceneManager.DeleteSave();
                return;
            }

            if (File.Exists(DefaultFilePath))
            {
                File.Delete(DefaultFilePath);
                Debug.Log($"[SaveManagerMenu] Sauvegarde supprimée : {DefaultFilePath}");
            }
            else
            {
                Debug.Log("[SaveManagerMenu] Aucune sauvegarde à supprimer.");
            }
        }

        [MenuItem("Tools/Urban Colorist/Save/Ouvrir le dossier", priority = 21)]
        public static void OpenSaveFolder()
        {
            string target = Directory.Exists(DefaultFolderPath) ? DefaultFolderPath : Application.persistentDataPath;
            EditorUtility.RevealInFinder(target);
        }
    }
}
#endif