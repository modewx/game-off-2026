using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "DoScheduleAction", story: "Do [Schedule]", category: "Action", id: "ac8caa2dfb07bc4203cefb0f2eb27355")]
public partial class DoScheduleAction : StateAction
{
    [SerializeReference] public BlackboardVariable<NpcSchedule> Schedule;

    private const float k_ArriveTolerance = 0.1f;
    private const float k_CrowdRadius = 1.5f;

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
            SetModes(NavigationState.Walking, InteractState.NoInteract);
        }
        else if (currentTarget != null && Arrived())
        {
            SetModes(NavigationState.Idle, InteractState.ReadyToInteract);
        }
        return Status.Running;
    }

    private bool Arrived()
    {
        if (navmeshAgent.pathPending) return false;
        if (navmeshAgent.remainingDistance <= navmeshAgent.stoppingDistance + k_ArriveTolerance) return true;
        bool blocked = !navmeshAgent.isStopped && navmeshAgent.velocity.sqrMagnitude < 0.01f;
        return blocked && navmeshAgent.remainingDistance <= k_CrowdRadius;
    }
}
