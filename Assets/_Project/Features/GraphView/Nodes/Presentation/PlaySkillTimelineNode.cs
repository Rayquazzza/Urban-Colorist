using System.Linq;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[NodeCategory("Timeline")]
public class PlaySkillTimelineNode : ActionNode
{
    public TimelineAsset timeline;
    private PlayableDirector director;
    private bool isPlaying;

    public override void OnStart()
    {
//#if UNITY_EDITOR
//        var owningSchematic = SchematicLookup.FindOwningSchematic(this);
//        if (owningSchematic != null)
//            ValidateExpectedSignals(owningSchematic);
//#endif

//        director = Object.FindFirstObjectByType<PlayableDirector>();

//        var receiver = director.GetComponent<SignalReceiver>();
//        if (receiver == null)
//            receiver = director.gameObject.AddComponent<SignalReceiver>();
//        receiver.Setup(blackBoard);

//        SkillTimelineBinder.Bind(director, timeline, blackBoard);
//        ExposedReferenceBinder.BindAll(director, timeline, blackBoard);

//        var signalTracks = timeline.GetOutputTracks().Where(t => t is SignalTrack);
//        foreach (var track in signalTracks)
//            director.SetGenericBinding(track, receiver.gameObject);

//        director.playableAsset = timeline;
//        director.Play();
//        isPlaying = true;
//        director.stopped += OnDirectorStopped;
    }

#if UNITY_EDITOR
    private void ValidateExpectedSignals(Schematic owningSchematic)
    {
        var signalsInTimeline = new System.Collections.Generic.HashSet<string>();
        foreach (var track in timeline.GetOutputTracks())
        {
            if (track is not SignalTrack) continue;
            foreach (var marker in track.GetMarkers())
            {
                if (marker is SignalEmitter emitter && emitter.asset != null)
                    signalsInTimeline.Add(emitter.asset.name);
            }
        }

        foreach (var node in owningSchematic.nodes)
        {
            if (node is WaitForTimelineSignalNode waitNode && waitNode.expectedSignal != null)
            {
                if (!signalsInTimeline.Contains(waitNode.expectedSignal.name))
                    Debug.LogWarning(
                        $"[{owningSchematic.name}] '{timeline.name}' : le node attend le signal '{waitNode.expectedSignal.name}' mais aucun SignalEmitter correspondant n'existe dans cette Timeline. Le skill va rester bloqué en jeu.",
                        owningSchematic);
            }
        }
    }
#endif

    private void OnDirectorStopped(PlayableDirector d)
    {
        isPlaying = false;
        director.stopped -= OnDirectorStopped;
    }

    public override void OnStop() { }
    public override State OnUpdate() => isPlaying ? State.Running : State.Success;
}