#if UNITY_EDITOR
using System.Linq;
using UnityEditor;

public static class SchematicLookup
{
    public static Schematic FindOwningSchematic(Node node)
    {
        var path = AssetDatabase.GetAssetPath(node);
        if (string.IsNullOrEmpty(path)) return null;
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Schematic>().FirstOrDefault();
    }
#endif
}


