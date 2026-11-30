using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Adds a condition to every rule and effect below it. It doesn't check anything now. Between a Schedule Entry and its
// Conversation Interaction it's a requirement for the interaction instead, like Required Storyline is for the entry.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "When", story: "When [Who] matches", category: "Rules", id: "00d3abd11f6b4f25a231fc3827d1188b")]
public partial class WhenModifier : ConditionModifier
{
    [SerializeReference] public BlackboardVariable<Role> Who;
    [SerializeReference] public BlackboardVariable<bool> Negate;
    // fields left at NoValue or empty aren't checked.
    [SerializeReference] public BlackboardVariable<EmotionalState> Emotion;
    [SerializeReference] public BlackboardVariable<NavigationState> Navigation;
    [SerializeReference] public BlackboardVariable<DrunkLevel> Drunk;
    [SerializeReference] public BlackboardVariable<Activity> Activity;
    [SerializeReference] public BlackboardVariable<BodyType> BodyType;
    [SerializeReference] public BlackboardVariable<OptionalBool> Burning;
    // e.g. False for chatter while a Wait holds back its Conversation Interaction
    [SerializeReference] public BlackboardVariable<OptionalBool> ReadyToInteract;


    // exact id of schedule entry, not used
    // [SerializeReference] public BlackboardVariable<string> Routine;
    
    [SerializeReference] public BlackboardVariable<StorylineAsset> StorylineIs;
    [SerializeReference] public BlackboardVariable<StorylineAsset> PreviousStorylineIs;
    // Who's value of this Fact compared to Fact Value (a Bool: 1 true, 0 false); a Fact never set has its Default.
    // Empty: not checked.
    [SerializeReference] public BlackboardVariable<FactAsset> Fact;
    [SerializeReference] public BlackboardVariable<NumberCompare> FactCompare = new(NumberCompare.Is);
    [SerializeReference] public BlackboardVariable<float> FactValue = new(1f);

    
    [SerializeReference] public BlackboardVariable<OptionalBool> ShifgrethorBroken;
    [SerializeReference] public BlackboardVariable<string> CameFrom;


    public override StateCondition Condition => new()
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
            readyToInteract = ReadyToInteract.ValueOrDefault(),
            shifgrethorBroken = ShifgrethorBroken.ValueOrDefault(),
            //routine = Routine.ValueOrDefault()?.Trim(),
            cameFrom = CameFrom.ValueOrDefault()?.Trim(),
            storyline = StorylineIs.StorylineId(),
            previousStoryline = PreviousStorylineIs.StorylineId(),
            fact = Fact.ValueOrDefault(),
            factCompare = FactCompare.ValueOrDefault(),
            factValue = FactValue.ValueOrDefault(),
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
        FactAsset fact = Fact.ValueOrDefault();
        if (fact != null)
        {
            if (!fact.Fits(FactValue.ValueOrDefault()))
                LogFailure($"When: Fact {fact.Id} is a {fact.Type}, but Fact Value is {FactValue.ValueOrDefault()}.");
            if (fact.Type == FactType.Bool && FactCompare.ValueOrDefault() != NumberCompare.Is)
                LogFailure($"When: Fact {fact.Id} is a Bool, so Fact Compare should be Is.");
        }
        return base.OnStart();
    }
}
