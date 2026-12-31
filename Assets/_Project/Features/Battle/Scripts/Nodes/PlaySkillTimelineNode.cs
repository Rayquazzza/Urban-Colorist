using System;
using System.Collections.Generic;
using System.Linq;
using Features.Battle;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[Serializable]
public sealed class SkillTimelineVariant
{
    public TimelineAsset timeline;
    [Tooltip("Sprites noir et blanc empilés de l'arrière vers l'avant (1 pour carte haute, 2 pour paire, jusqu'à 5).")]
    public Sprite[] graffitiLayers;
    [Min(0f), Tooltip("0 = utilise la durée par défaut du rig.")]
    public float dissolveDurationOverride;
    [Min(0f), Tooltip("0 = calculée via la vitesse par défaut du rig.")]
    public float flightDurationOverride;
}

[NodeCategory("Timeline")]
public class PlaySkillTimelineNode : ActionNode
{
    private static readonly Dictionary<string, int> _lastVariantByGuid = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _lastVariantByGuid.Clear();

    [Header("Timeline unique (compatibilité)")]
    public TimelineAsset timeline;
    public Sprite[] defaultGraffitiLayers;

    [Header("Variantes aléatoires (prioritaires si non vides)")]
    public List<SkillTimelineVariant> variants = new();

    private PlayableDirector director;
    private bool isPlaying;

    public override void OnStart()
    {
#if UNITY_EDITOR
        var owningSchematic = SchematicLookup.FindOwningSchematic(this);
        if (owningSchematic != null)
            ValidateExpectedSignals(owningSchematic);
#endif

        SkillTimelineVariant chosen = SelectVariant();
        TimelineAsset activeTimeline = chosen != null && chosen.timeline != null ? chosen.timeline : timeline;

        if (activeTimeline == null)
        {
            Debug.LogError($"[PlaySkillTimelineNode] Aucune TimelineAsset assignée sur '{name}'.");
            isPlaying = false;
            return;
        }

        director = UnityEngine.Object.FindFirstObjectByType<PlayableDirector>();
        if (director == null)
        {
            Debug.LogError("[PlaySkillTimelineNode] Aucun PlayableDirector trouvé dans la scène.");
            isPlaying = false;
            return;
        }

        var receiver = director.GetComponent<TimelineSignalBridge>();
        if (receiver == null)
            receiver = director.gameObject.AddComponent<TimelineSignalBridge>();
        receiver.Setup(blackBoard);

        ConfigureGraffitiRig(chosen);

        SkillTimelineBinder.Bind(director, activeTimeline, blackBoard);
        ExposedReferenceBinder.BindAll(director, activeTimeline, blackBoard);

        var signalTracks = activeTimeline.GetOutputTracks().Where(t => t is SignalTrack);
        foreach (var track in signalTracks)
            director.SetGenericBinding(track, receiver.gameObject);

        director.playableAsset = activeTimeline;
        director.stopped -= OnDirectorStopped;
        director.stopped += OnDirectorStopped;
        director.Play();
        isPlaying = true;
    }

    private SkillTimelineVariant SelectVariant()
    {
        if (variants == null || variants.Count == 0)
            return null;

        var validIndices = new List<int>(variants.Count);
        for (int i = 0; i < variants.Count; i++)
        {
            if (variants[i] != null && variants[i].timeline != null)
                validIndices.Add(i);
        }

        if (validIndices.Count == 0)
            return null;

        if (validIndices.Count == 1)
            return variants[validIndices[0]];

        string key = string.IsNullOrEmpty(guid) ? name : guid;
        _lastVariantByGuid.TryGetValue(key, out int lastIndex);

        int pick = validIndices[UnityEngine.Random.Range(0, validIndices.Count)];
        if (pick == lastIndex)
        {
            var candidates = validIndices.Where(i => i != lastIndex).ToList();
            pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        _lastVariantByGuid[key] = pick;
        return variants[pick];
    }

    private void ConfigureGraffitiRig(SkillTimelineVariant chosen)
    {
        if (blackBoard == null)
            return;

        GraffitiVFXPresenter presenter = blackBoard.GetValue<GraffitiVFXPresenter>(CombatBlackboardKeys.GraffitiPresenter);
        if (presenter == null)
            return;

        Sprite[] layers = (chosen != null && chosen.graffitiLayers != null && chosen.graffitiLayers.Length > 0)
    ? chosen.graffitiLayers
    : defaultGraffitiLayers;
        if (layers == null || layers.Length == 0)
        {
            presenter.ResetRig();
            return;
        }

        IReadOnlyList<Card> playedCards = blackBoard.GetValue<IReadOnlyList<Card>>(CombatBlackboardKeys.PlayedCards);
        GameObject casterObject = blackBoard.GetValue<GameObject>(CombatBlackboardKeys.CasterObject);
        GameObject targetObject = blackBoard.GetValue<GameObject>(CombatBlackboardKeys.TargetObject);
        bool isPlayerAction = blackBoard.GetValue<bool>(CombatBlackboardKeys.IsPlayerAction);

        float dissolveOverride = chosen != null ? chosen.dissolveDurationOverride : 0f;
        float flightOverride = chosen != null ? chosen.flightDurationOverride : 0f;

        presenter.Prepare(layers, playedCards, casterObject, targetObject, isPlayerAction, dissolveOverride, flightOverride);
    }

#if UNITY_EDITOR
    private void ValidateExpectedSignals(Schematic owningSchematic)
    {
        var timelinesToCheck = new List<TimelineAsset>();
        if (variants != null && variants.Count > 0)
        {
            foreach (var v in variants)
            {
                if (v != null && v.timeline != null)
                    timelinesToCheck.Add(v.timeline);
            }
        }
        else if (timeline != null)
        {
            timelinesToCheck.Add(timeline);
        }

        foreach (var tl in timelinesToCheck)
        {
            var signalsInTimeline = new HashSet<string>();
            foreach (var track in tl.GetOutputTracks())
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
                            $"[{owningSchematic.name}] '{tl.name}' : le node attend le signal '{waitNode.expectedSignal.name}' mais aucun SignalEmitter correspondant n'existe dans cette Timeline.",
                            owningSchematic);
                }
            }
        }
    }
#endif

    private void OnDirectorStopped(PlayableDirector d)
    {
        isPlaying = false;
        if (director != null)
            director.stopped -= OnDirectorStopped;
    }

    public override void OnStop()
    {
        if (director != null)
            director.stopped -= OnDirectorStopped;
    }

    public override State OnUpdate() => isPlaying ? State.Running : State.Success;
}