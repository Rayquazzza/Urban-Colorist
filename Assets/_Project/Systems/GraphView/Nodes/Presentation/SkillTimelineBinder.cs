using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public static class SkillTimelineBinder
{
    public static void Bind(PlayableDirector director, TimelineAsset asset, BlackBoard blackboard)
    {
        foreach (var track in asset.GetOutputTracks())
        {
            if (blackboard.TryGetValue<Object>(track.name, out var value))
                director.SetGenericBinding(track, value);
        }
    }
}