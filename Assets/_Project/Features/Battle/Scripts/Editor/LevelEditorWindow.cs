#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Features.Map;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace Features.Battle.Editor
{
    public sealed class LevelEditorWindow : OdinMenuEditorWindow
    {
        private const string LevelsFolderPath = "Assets/_Project/Features/Battle/Data/Levels";
        private const string DatabaseAssetPath = LevelsFolderPath + "/LevelDatabase.asset";

        private CreateNewLevelView _creator;
        private MapValidationView _validator;
        private LevelDatabase _database;

        [MenuItem("Tools/Urban Colorist/Level Editor")]
        private static void OpenWindow()
        {
            var window = GetWindow<LevelEditorWindow>("Level Editor");
            window.minSize = new Vector2(860f, 540f);
            window.Show();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureDatabaseExists();
            _creator = new CreateNewLevelView(this);
            _validator = new MapValidationView(() => _database);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _creator = null;
            _validator = null;
        }

        protected override OdinMenuTree BuildMenuTree()
        {
            EnsureDatabaseExists();

            var tree = new OdinMenuTree(supportsMultiSelect: false);
            tree.Config.DrawSearchToolbar = true;
            tree.DefaultMenuStyle = OdinMenuStyle.TreeViewStyle;
            MenuWidth = 260f;

            tree.Add("+ Nouveau Niveau", _creator);
            tree.Add("Database (Catalogue)", _database);
            tree.Add("Validation Map", _validator);

            if (Directory.Exists(LevelsFolderPath))
            {
                tree.AddAllAssetsAtPath("Niveaux", LevelsFolderPath, typeof(LevelData), true, true)
                    .AddThumbnailIcons();
            }

            return tree;
        }

        protected override void OnBeginDrawEditors()
        {
            if (MenuTree == null)
                return;

            var selected = MenuTree.Selection.SelectedValue as LevelData;

            SirenixEditorGUI.BeginHorizontalToolbar(MenuTree.Config.SearchToolbarHeight);
            {
                if (SirenixEditorGUI.ToolbarButton("Rafraîchir"))
                {
                    _validator?.RunValidation();
                    EditorApplication.delayCall += ForceMenuTreeRebuild;
                }

                if (SirenixEditorGUI.ToolbarButton("Sauvegarder"))
                {
                    AssetDatabase.SaveAssets();
                }

                GUILayout.FlexibleSpace();

                if (selected != null)
                {
                    if (SirenixEditorGUI.ToolbarButton("Ping"))
                    {
                        EditorGUIUtility.PingObject(selected);
                    }

                    if (SirenixEditorGUI.ToolbarButton("Dupliquer"))
                    {
                        DuplicateLevel(selected);
                    }

                    if (SirenixEditorGUI.ToolbarButton("Supprimer"))
                    {
                        DeleteLevel(selected);
                    }
                }
            }
            SirenixEditorGUI.EndHorizontalToolbar();
        }

        private void EnsureDatabaseExists()
        {
            if (_database != null)
                return;

            _database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabaseAssetPath);
            if (_database != null)
                return;

            Directory.CreateDirectory(LevelsFolderPath);
            _database = CreateInstance<LevelDatabase>();
            AssetDatabase.CreateAsset(_database, DatabaseAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private void CreateLevelAsset(string encounterId, string displayName)
        {
            if (string.IsNullOrWhiteSpace(encounterId))
            {
                EditorUtility.DisplayDialog("ID invalide", "Renseigne un EncounterId valide.", "OK");
                return;
            }

            Directory.CreateDirectory(LevelsFolderPath);
            string safeName = string.Join("_", encounterId.Trim().Split(Path.GetInvalidFileNameChars()));
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{LevelsFolderPath}/{safeName}.asset");

            var asset = CreateInstance<LevelData>();
            asset.name = safeName;

            var serialized = new SerializedObject(asset);
            serialized.FindProperty("_encounterId").stringValue = encounterId.Trim();
            serialized.FindProperty("_displayName").stringValue = string.IsNullOrWhiteSpace(displayName) ? encounterId.Trim() : displayName.Trim();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(asset, assetPath);
            EnsureDatabaseExists();
            _database.AddIfMissing(asset);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorApplication.delayCall += () =>
            {
                ForceMenuTreeRebuild();
                TrySelectMenuItemWithObject(asset);
            };
        }

        private void DuplicateLevel(LevelData source)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string targetPath = AssetDatabase.GenerateUniqueAssetPath(sourcePath);

            if (!AssetDatabase.CopyAsset(sourcePath, targetPath))
                return;

            var clone = AssetDatabase.LoadAssetAtPath<LevelData>(targetPath);
            if (clone != null)
            {
                var serialized = new SerializedObject(clone);
                serialized.FindProperty("_encounterId").stringValue = clone.name;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                EnsureDatabaseExists();
                _database.AddIfMissing(clone);
            }

            AssetDatabase.SaveAssets();
            EditorApplication.delayCall += () =>
            {
                ForceMenuTreeRebuild();
                if (clone != null)
                    TrySelectMenuItemWithObject(clone);
            };
        }

        private void DeleteLevel(LevelData target)
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Supprimer le niveau",
                $"Supprimer définitivement '{target.name}' ({target.EncounterId}) ?",
                "Supprimer",
                "Annuler");

            if (!confirmed)
                return;

            string path = AssetDatabase.GetAssetPath(target);
            EnsureDatabaseExists();
            _database.Remove(target);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.SaveAssets();

            EditorApplication.delayCall += ForceMenuTreeRebuild;
        }

        // -------------------- Vue de création --------------------

        private sealed class CreateNewLevelView
        {
            private readonly LevelEditorWindow _owner;

            [Title("Créer un nouveau LevelData")]
            [Required]
            [LabelText("Encounter ID (clé unique)")]
            [SerializeField] private string _encounterId = "level_1";

            [LabelText("Nom affiché")]
            [SerializeField] private string _displayName = "Niveau 1";

            public CreateNewLevelView(LevelEditorWindow owner)
            {
                _owner = owner;
            }

            [Button("Créer le LevelData", ButtonSizes.Large), GUIColor(0.25f, 0.8f, 0.45f)]
            private void Create()
            {
                _owner.CreateLevelAsset(_encounterId, _displayName);
            }
        }

        // -------------------- Vue de validation Map <-> Levels --------------------

        private sealed class MapValidationView
        {
            private readonly Func<LevelDatabase> _getDatabase;

            [Serializable]
            private struct ValidationRow
            {
                [ReadOnly] public MapNodeData NodeAsset;
                [ReadOnly] public string NodeId;
                [ReadOnly] public MapNodeType NodeType;
                [ReadOnly] public string EncounterId;
                [ReadOnly] public string Status;
            }

            [Title("Cohérence MapNodeData ↔ LevelDatabase")]
            [InfoBox("Vérifie que chaque nœud de combat dans Features/Map possède un EncounterId présent dans LevelDatabase.")]
            [TableList(IsReadOnly = true, AlwaysExpanded = true)]
            [SerializeField] private List<ValidationRow> _rows = new List<ValidationRow>();

            public MapValidationView(Func<LevelDatabase> getDatabase)
            {
                _getDatabase = getDatabase;
                RunValidation();
            }

            [Button("Vérifier les liaisons", ButtonSizes.Medium)]
            public void RunValidation()
            {
                _rows.Clear();
                LevelDatabase db = _getDatabase?.Invoke();
                db?.RebuildLookup();

                string[] guids = AssetDatabase.FindAssets("t:MapNodeData");
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var node = AssetDatabase.LoadAssetAtPath<MapNodeData>(path);
                    if (node == null)
                        continue;

                    string status;
                    if (string.IsNullOrWhiteSpace(node.EncounterId))
                    {
                        status = node.NodeType switch
                        {
                            MapNodeType.Start => "OK (Point d'entrée)",
                            MapNodeType.Event => "Optionnel (Event)",
                            _ => "ERREUR : vide"
                        };
                    }
                    else if (db != null && db.TryGetLevel(node.EncounterId, out _))
                        status = "OK";
                    else
                        status = "ERREUR : introuvable";

                    _rows.Add(new ValidationRow
                    {
                        NodeAsset = node,
                        NodeId = node.NodeId,
                        NodeType = node.NodeType,
                        EncounterId = node.EncounterId,
                        Status = status
                    });
                }
            }
        }
    }
}
#endif