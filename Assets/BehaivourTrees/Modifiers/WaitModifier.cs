using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// holds back what's below it, adding to the Waits around it: a Schedule Entry (it still matches), its Conversation
// Interaction (from arriving), a Say Auto's first line, a Say, or a Set under a Conversation Interaction (after the one before)
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Wait", story: "Wait [Seconds] seconds", category: "Flow", id: "9ff8a7a9f9c8422cbb42c1c6f2efaf86")]
public partial class WaitModifier : PassThroughModifier
{
    [SerializeReference] public BlackboardVariable<float> Seconds = new(1f);
    // on: the entry's hours ending while this holds back its Schedule Entry or Conversation Interaction sets Storyline If Missed
    [SerializeReference] public BlackboardVariable<bool> IfWaitingWhenHourChangesSetMissedStoryline;

    protected override Status OnStart()
    {
        if (Seconds.ValueOrDefault() <= 0f) LogFailure("Wait has no Seconds, so it holds nothing back.");
        return base.OnStart();
    }
}
