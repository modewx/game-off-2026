using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Adds a condition to every rule and effect below it. It doesn't check anything now.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "When", story: "When [Who] matches", category: "Rules", id: "00d3abd11f6b4f25a231fc3827d1188b")]
public partial class WhenModifier : PassThroughModifier
{
    [SerializeReference] public BlackboardVariable<Role> Who;
    [SerializeReference] public BlackboardVariable<bool> Negate;
    // Fields left at NoValue or empty aren't checked.
    [SerializeReference] public BlackboardVariable<EmotionalState> Emotion;
    [SerializeReference] public BlackboardVariable<OptionalBool> ShifgrethorBroken;
    [SerializeReference] public BlackboardVariable<string> Routine;
    [SerializeReference] public BlackboardVariable<string> CameFrom;
    [SerializeReference] public BlackboardVariable<StorylineAsset> StorylineIs;
    [SerializeReference] public BlackboardVariable<StorylineAsset> PreviousStorylineIs;

    public StateCondition Condition => new()
    {
        who = Who.ValueOrDefault(),
        negate = Negate.ValueOrDefault(),
        pattern = new StatePattern
        {
            emotion = Emotion.ValueOrDefault(),
            shifgrethorBroken = ShifgrethorBroken.ValueOrDefault(),
            routine = Routine.ValueOrDefault()?.Trim(),
            cameFrom = CameFrom.ValueOrDefault()?.Trim(),
            storyline = StorylineIs.StorylineId(),
            previousStoryline = PreviousStorylineIs.StorylineId(),
        },
    };

    protected override Status OnStart()
    {
        if (Condition.pattern.Count == 0)
        {
            LogFailure("When has no values set, so it always matches.");
        }
        if (Who.ValueOrDefault() != Role.Default && !NpcWorld.Instance.Has(Who.ValueOrDefault()))
        {
            LogFailure($"When: no NPC has the role {Who.ValueOrDefault()}.");
        }
        return base.OnStart();
    }
}
