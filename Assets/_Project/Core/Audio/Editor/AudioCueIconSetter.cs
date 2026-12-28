using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Core.Audio;

[InitializeOnLoad]
public static class AudioCueIconSetter
{
    private const string CustomIconPath = "Assets/_Project/Core/Audio/Editor/Icons/AudioCueIcon.png";

    static AudioCueIconSetter()
    {
        EditorApplication.delayCall += ApplyIcon;
    }

    private static void ApplyIcon()
    {
        var script = MonoScript.FromScriptableObject(ScriptableObject.CreateInstance<AudioCue>());
        if (script == null) return;

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(CustomIconPath);

        // Fallback : icône audio native de Unity si tu n'as pas encore de PNG
        if (icon == null)
        {
            var content = EditorGUIUtility.IconContent("AudioSource Icon");
            icon = content?.image as Texture2D;
        }

        if (icon == null) return;

        // Évite de marquer l'asset comme modifié en boucle
        if (EditorGUIUtility.GetIconForObject(script) == icon) return;

        EditorGUIUtility.SetIconForObject(script, icon);
        EditorUtility.SetDirty(script);
    }
}