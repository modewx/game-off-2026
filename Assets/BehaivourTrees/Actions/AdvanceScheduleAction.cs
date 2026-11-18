using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "AdvanceSchedule", story: "Advance [Npc] Schedule [Index]", category: "Action", id: "3b7ff881fee757ced77e3be5f8fcac31")]
public partial class AdvanceScheduleAction : Action
{
    [SerializeReference] public BlackboardVariable<NpcSchedule> NpcSchedule;
    private bool success;

    protected override Status OnStart()
    {
        success = NpcSchedule.Value.AdvanceSchedule();
        return success ? Status.Success : Status.Failure;
    }

    protected override Status OnUpdate()
    {
        return success ? Status.Success : Status.Failure;
    }

    protected override void OnEnd()
    {
    }
}

