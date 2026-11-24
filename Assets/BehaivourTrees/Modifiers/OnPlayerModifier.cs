using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Runs its children in order like a Sequence. It fires at the moment the check starts to hold, with the Whens around it
// holding too and within the Hour above it, and again each time it starts to hold after it stopped. Inside a Schedule
// Entry, only while the NPC follows that entry.
// A Set under it applies when it fires, e.g. Set Fact ReachedNobles to remember that the player got there.
// A Conversation Interaction under it is played when it fires, as soon as the player is free, whatever entry or storyline
// the NPC is on; One Shot plays it the first time only. Set nodes under that interaction apply once it's heard.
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

    // What a node under it reacts with: the Whens around the node, the Schedule Entry this is in, then this check; and
    // the hours of the Hour above.
    internal List<StateCondition> TriggerConditions(Node node, out int startHour, out int endHour)
    {
        List<StateCondition> conditions = NodeContext.ConditionsAbove(node);
        ScheduleEntryModifier entry = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        if (entry != null) conditions.Add(entry.WhileFollowing);
        conditions.Add(Condition);
        HourModifier hours = NodeContext.FindAbove<HourModifier>(this);
        startHour = hours != null ? hours.StartHour : 0;
        endHour = hours != null ? hours.EndHour : int.MaxValue;
        return conditions;
    }
}
