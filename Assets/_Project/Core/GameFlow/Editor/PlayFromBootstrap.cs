#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.GameFlow.Editor
{
    [InitializeOnLoad]
    public static class PlayFromBootstrap
    {
        private const string BootstrapScenePath = "Assets/_Project/Scenes/Bootstrap.unity";
        private const string MenuPath = "Tools/Urban Colorist/Play From Bootstrap";
        private const string PrefKey = "UrbanColorist.PlayFromBootstrap";
        public const string TargetScenePrefKey = "UrbanColorist.PlayFromBootstrap.TargetScene";

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        static PlayFromBootstrap()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            ApplyStartScene();
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            IsEnabled = !IsEnabled;
            ApplyStartScene();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, IsEnabled);
            return true;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                if (!IsEnabled)
                {
                    EditorPrefs.DeleteKey(TargetScenePrefKey);
                    return;
                }

                // Ne pas écraser la scène cible si le bouton "Tester ce niveau" vient de la définir
                if (EditorPrefs.HasKey("UrbanColorist.Debug.LevelAssetPath"))
                    return;

                Scene activeScene = SceneManager.GetActiveScene();
                string bootstrapName = System.IO.Path.GetFileNameWithoutExtension(BootstrapScenePath);

                if (activeScene.IsValid() && activeScene.name != bootstrapName)
                    EditorPrefs.SetString(TargetScenePrefKey, activeScene.name);
                else
                    EditorPrefs.DeleteKey(TargetScenePrefKey);
            }
        }

        private static void ApplyStartScene()
        {
            if (!IsEnabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            SceneAsset bootstrapScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapScenePath);
            if (bootstrapScene == null)
            {
                Debug.LogWarning($"[PlayFromBootstrap] Scène introuvable : {BootstrapScenePath}");
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            EditorSceneManager.playModeStartScene = bootstrapScene;
        }
    }
}
#endif