using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

// Chatter said by the NPC's AutomaticChatter outside conversations, e.g. while walking. Not added to any conversation.
// Under a Schedule Entry it's only used while the NPC follows that entry; under When, while the conditions hold.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say Auto", story: "automatically says [Lines]", category: "Action", id: "3f9a62fafe0f4d1f9dba6041d5b1babb")]
public partial class SaysAutoAction : Action
{
    // One phrase per line, said in turn.
    [SerializeReference] public BlackboardVariable<string> Lines;
    [SerializeReference] public BlackboardVariable<float> SecondsPerLine = new(3f);
    // Pause after the last phrase before starting again; 0 starts again straight away.
    [SerializeReference] public BlackboardVariable<float> Interval = new(0f);

    protected override Status OnStart()
    {
        if (!GameObject.TryGetComponent(out NpcSchedule schedule))
        {
            LogFailure("Auto Says needs an NpcSchedule on the agent.", isError: true);
            return Status.Failure;
        }

        var lines = new List<AutomaticLine>();
        foreach (string text in (Lines.ValueOrDefault() ?? string.Empty).Split('\n'))
        {
            if (!string.IsNullOrWhiteSpace(text)) lines.Add(new AutomaticLine { text = text.Trim(), seconds = SecondsPerLine.ValueOrDefault(3f) });
        }
        if (lines.Count == 0)
        {
            LogFailure("Auto Says has no lines.");
            return Status.Success;
        }

        var conditions = NodeContext.AllAbove<WhenModifier>(this).ConvertAll(w => w.Condition);
        ScheduleEntryModifier entry = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        if (entry != null) conditions.Add(entry.WhileFollowing);

        NpcWorld.Instance.AddChatter(new Chatter
        {
            owner = schedule.role,
            conditions = conditions,
            phase = new AutomaticPhase { interval = Interval.ValueOrDefault(), lines = lines },
        });
        return Status.Success;
    }
}
