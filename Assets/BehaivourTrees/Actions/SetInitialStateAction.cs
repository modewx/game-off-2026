using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

// Changes only the fields with a value, on the Schedule Entry's copy and on the NPC's starting state.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Set Initial State", story: "Set initial state", category: "Rules", id: "4cebe4b96d3d4b8f800c3f5106ebcb87")]
public partial class SetInitialStateAction : Action, IUsesScheduleEntry
{
    // Fields left at NoValue or empty aren't changed.
    [SerializeReference] public BlackboardVariable<EmotionalState> Emotion;
    [SerializeReference] public BlackboardVariable<DrunkLevel> Drunk;
    [SerializeReference] public BlackboardVariable<Activity> Activity;
    [SerializeReference] public BlackboardVariable<BodyType> BodyType;
    [SerializeReference] public BlackboardVariable<OptionalBool> ShifgrethorBroken;
    [SerializeReference] public BlackboardVariable<StorylineAsset> ToStoryline;

    private ScheduleEntryModifier m_ScheduleEntry;

    public void SetScheduleEntry(ScheduleEntryModifier entry) => m_ScheduleEntry = entry;
    public ScheduleEntryModifier GetScheduleEntry() => m_ScheduleEntry;

    protected override Status OnStart()
    {
        if (m_ScheduleEntry == null)
        {
            LogFailure("Set Initial State must be under a Schedule Entry.", isError: true);
            return Status.Failure;
        }

        var pattern = new StatePattern
        {
            emotion = Emotion.ValueOrDefault(),
            drunk = Drunk.ValueOrDefault(),
            activity = Activity.ValueOrDefault(),
            bodyType = BodyType.ValueOrDefault(),
            shifgrethorBroken = ShifgrethorBroken.ValueOrDefault(),
            storyline = ToStoryline.StorylineId(),
        };
        if (pattern.Count == 0) LogFailure("Set Initial State has no values set, so it changes nothing.");

        m_ScheduleEntry.ModifyInitialState(pattern);
        return Status.Success;
    }
}
