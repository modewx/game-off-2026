using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Like When, for something about the player: re-checked whenever the rules and effects below it are. Above a Schedule
// Entry the entry comes and goes with it; between a Schedule Entry and its Conversation Interaction only the interaction
// does, e.g. Can Interact At Least 1 offers it only while the player is close enough to press Q.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "When Player", story: "When player [Check] [Compare] [Value] from [Who] [At]", category: "Rules", id: "1ff98bd0e1bf49b5af847b78a7713634")]
public partial class WhenPlayerModifier : ConditionModifier
{
    [SerializeReference] public BlackboardVariable<PlayerCheck> Check;
    [SerializeReference] public BlackboardVariable<NumberCompare> Compare = new(NumberCompare.AtLeast);
    [SerializeReference] public BlackboardVariable<float> Value = new(1f);
    // What the check measures from, e.g. the distance to it. Default: this NPC.
    [SerializeReference] public BlackboardVariable<Role> Who;
    // A place to measure from instead of Who.
    [SerializeReference] public BlackboardVariable<NavigationTargetAsset> At;

    private GameObject m_At;

    public override StateCondition Condition => new()
    {
        who = Who.ValueOrDefault(),
        player = new PlayerCondition { check = Check.ValueOrDefault(), compare = Compare.ValueOrDefault(), value = Value.ValueOrDefault(), at = m_At },
    };

    protected override Status OnStart()
    {
        if (Check.ValueOrDefault() == null) LogFailure("When Player has no Check, so it never matches.", isError: true);
        NavigationTargetAsset at = At.ValueOrDefault();
        if (at != null && !at.TryFind(GameObject.scene, out m_At)) LogFailure($"When Player: no scene object named {at.Id}.", isError: true);
        return base.OnStart();
    }
}
