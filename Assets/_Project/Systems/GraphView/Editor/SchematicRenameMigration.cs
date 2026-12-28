using UnityEditor;
using UnityEngine;

public static class SchematicRenameMigration
{
    [MenuItem("Tools/Schematic/Rename All Existing Schematics")]
    public static void RenameAll()
    {
        var guids = AssetDatabase.FindAssets("t:Schematic");
        int count = 0;

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var schematic = AssetDatabase.LoadAssetAtPath<Schematic>(path);
            if (schematic == null) continue;

            string parentAssetName = System.IO.Path.GetFileNameWithoutExtension(path);
            schematic.name = $"{parentAssetName}_Schematic";
            EditorUtility.SetDirty(schematic);

            foreach (var node in schematic.nodes)
            {
                if (node == null) continue;
                node.name = $"{schematic.name}_{node.GetType().Name}";
                EditorUtility.SetDirty(node);
            }

            count++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"{count} Schematic(s) renommé(s).");
    }
}