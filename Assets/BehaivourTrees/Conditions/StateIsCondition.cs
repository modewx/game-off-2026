using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// For graphs that run the NPC live. Inside a rules tree it would be checked once, at build time.
[Serializable, GeneratePropertyBag]
[Condition(name: "State Is", story: "[Who] matches", category: "Rules", id: "3cd7a929316847afa3333b083fc0398a")]
public partial class StateIsCondition : Condition
{
    [SerializeReference] public BlackboardVariable<Role> Who;
    [SerializeReference] public BlackboardVariable<bool> Negate;
    // Fields left at NoValue or empty aren't checked.
    [SerializeReference] public BlackboardVariable<EmotionalState> Emotion;
    [SerializeReference] public BlackboardVariable<NavigationState> Navigation;
    [SerializeReference] public BlackboardVariable<DrunkLevel> Drunk;
    [SerializeReference] public BlackboardVariable<Activity> Activity;
    [SerializeReference] public BlackboardVariable<BodyType> BodyType;
    [SerializeReference] public BlackboardVariable<OptionalBool> Burning;
    [SerializeReference] public BlackboardVariable<OptionalBool> ShifgrethorBroken;
    [SerializeReference] public BlackboardVariable<string> Routine;
    [SerializeReference] public BlackboardVariable<string> CameFrom;
    [SerializeReference] public BlackboardVariable<StorylineAsset> StorylineIs;
    [SerializeReference] public BlackboardVariable<StorylineAsset> PreviousStorylineIs;

    public override bool IsTrue()
    {
        if (!GameObject.TryGetComponent(out InternalState self)) return false;
        var condition = new StateCondition
        {
            who = Who.ValueOrDefault(),
            negate = Negate.ValueOrDefault(),
            pattern = new StatePattern
            {
                emotion = Emotion.ValueOrDefault(),
                navigation = Navigation.ValueOrDefault(),
                drunk = Drunk.ValueOrDefault(),
                activity = Activity.ValueOrDefault(),
                bodyType = BodyType.ValueOrDefault(),
                burning = Burning.ValueOrDefault(),
                shifgrethorBroken = ShifgrethorBroken.ValueOrDefault(),
                routine = Routine.ValueOrDefault()?.Trim(),
                cameFrom = CameFrom.ValueOrDefault()?.Trim(),
                storyline = StorylineIs.StorylineId(),
                previousStoryline = PreviousStorylineIs.StorylineId(),
            },
        };
        return NpcWorld.Instance.Holds(self.data.characterRole, condition);
    }
}
