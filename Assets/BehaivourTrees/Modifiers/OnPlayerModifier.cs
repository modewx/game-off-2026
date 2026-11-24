using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Runs its children in order like a Sequence. Each Set under it applies at the moment the check starts to hold, with the
// Whens around it holding too, and again each time it starts to hold after it stopped; e.g. Set Fact ReachedNobles to
// remember that the player got there. Inside a Schedule Entry, only while the NPC follows that entry.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "On Player", story: "On player [Check] [Compare] [Value] from [Who] [At]", category: "Rules", id: "44578e0da1c147379033a0d507622891")]
public partial class OnPlayerModifier : InOrderComposite
{
    [SerializeReference] public BlackboardVariable<PlayerCheck> Check;
    [SerializeReference] public BlackboardVariable<NumberCompare> Compare = new(NumberCompare.AtLeast);
    [SerializeReference] public BlackboardVariable<float> Value = new(1f);
    // What the check measures from, e.g. the distance to it. Default: this NPC.
    [SerializeReference] public BlackboardVariable<Role> Who;
    // A place to measure from instead of Who.
    [SerializeReference] public BlackboardVariable<NavigationTargetAsset> At;

    private GameObject m_At;

    internal StateCondition Condition => new()
    {
        who = Who.ValueOrDefault(),
        player = new PlayerCondition { check = Check.ValueOrDefault(), compare = Compare.ValueOrDefault(), value = Value.ValueOrDefault(), at = m_At },
    };

    protected override Status OnStart()
    {
        if (Check.ValueOrDefault() == null)
        {
            LogFailure("On Player needs a Check.", isError: true);
            return Status.Failure;
        }
        NavigationTargetAsset at = At.ValueOrDefault();
        if (at != null && !at.TryFind(GameObject.scene, out m_At)) LogFailure($"On Player: no scene object named {at.Id}.", isError: true);
        return RunChildren();
    }
}
