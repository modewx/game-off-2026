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

    private ScheduleEntry schedule;
    private bool validSchedule;

    private NavMeshAgent navmeshAgent;

    protected override Status OnStart()
    {
        validSchedule = Schedule.Value.TryGetEntry(Schedule.Value.GetCurrentHour(), out ScheduleEntry schedule);
        navmeshAgent = Schedule.Value.GetComponent<NavMeshAgent>();
        if (validSchedule)
        {

            navmeshAgent.destination = schedule.target.transform.position;
            return Status.Running;
        }
        else
        {
            return Status.Failure;
        }


    }

    protected override Status OnUpdate()
    {
        if (navmeshAgent.pathPending && navmeshAgent.pathStatus != NavMeshPathStatus.PathInvalid)
        {

            Debug.Log($"----- Continuing Route: agent.pathPending {navmeshAgent.pathPending}");
            Debug.Log($"----- agent.pathPending {navmeshAgent.pathStatus.ToString()}");
            if (navmeshAgent.pathStatus == NavMeshPathStatus.PathComplete)
            {
                return Status.Success;
            }
            return Status.Running;
        }
        else
        {
            return Status.Failure;
        }
    }

    protected override void OnEnd()
    {

    }
}

