using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "DoScheduleAction", story: "Do [Schedule]", category: "Action", id: "ac8caa2dfb07bc4203cefb0f2eb27355")]
public partial class DoScheduleAction : Action
{
    [SerializeReference] public BlackboardVariable<NpcSchedule> Schedule;

    private NavMeshAgent navmeshAgent;
    private GameObject currentTarget;

    protected override Status OnStart()
    {
        navmeshAgent = Schedule.Value.GetComponent<NavMeshAgent>();
        currentTarget = null;
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        var npc = Schedule.Value;
        if (npc.TryGetEntry(npc.GetCurrentHour(), out var entry) && entry.target != currentTarget)
        {
            currentTarget = entry.target;
            navmeshAgent.destination = currentTarget.transform.position;
        }
        return Status.Running;
    }
}