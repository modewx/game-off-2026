using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say", story: "[Npc] Says [Line] for [LengthSeconds]", category: "Action", id: "869b57fd082ed81e2e256244f06f52be")]
public partial class SayAction : StateAction, IUsesScheduleEntry
{
    [SerializeReference] public BlackboardVariable<string> Line;
    [SerializeReference] public BlackboardVariable<float> LengthSeconds = new BlackboardVariable<float>(2.0f);

    private ScheduleEntryModifier m_ScheduleEntry; // set by the Schedule Entry above this node

    public void SetScheduleEntry(ScheduleEntryModifier entry) => m_ScheduleEntry = entry;
    public ScheduleEntryModifier GetScheduleEntry() => m_ScheduleEntry;

    protected override Status OnStart()
    {
        ScheduleEntryModifier entry = GetScheduleEntry();
        if (entry == null) return Status.Running;

        entry.AddLine(new ConversationLine
        {
            speaker = State != null ? State.data.characterRole : Role.Default,
            text = Line.Value,
            type = BubbleType.Basic,
            seconds = LengthSeconds.Value,
        });
        return Status.Success;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

