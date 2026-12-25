using System.Reflection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public static class ExposedReferenceBinder
{
    public static void BindAll(PlayableDirector director, TimelineAsset timeline, BlackBoard blackBoard)
    {
        foreach (var track in timeline.GetOutputTracks())
        {
            foreach (var clipData in track.GetClips())
            {
                var asset = clipData.asset;
                if (asset == null) continue;

                BindTransformRefs(asset, director, blackBoard);
                // -> add new types of exposed references here as needed.
            }
        }
    }

    private static void BindTransformRefs(object asset, PlayableDirector director, BlackBoard blackBoard)
    {
        foreach (var field in asset.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.FieldType != typeof(BoundTransformRef)) continue;

            var boundRef = (BoundTransformRef)field.GetValue(asset);
            if (boundRef == null || string.IsNullOrEmpty(boundRef.blackboardKey)) continue;

            if (blackBoard.TryGetValue<Transform>(boundRef.blackboardKey, out var value))
                director.SetReferenceValue(boundRef.reference.exposedName, value);
        }
    }

}