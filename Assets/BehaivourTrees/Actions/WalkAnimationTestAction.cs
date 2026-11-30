using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Walk Animation Test Lane", story: "Patrol the current schedule lane", category: "Action/Testing", id: "491f663ae927458e989c6c43d80cae28")]
public partial class WalkAnimationTestAction : StateAction
{
    [SerializeReference] public BlackboardVariable<float> TurnaroundSeconds = new(0.2f);
    [SerializeReference] public BlackboardVariable<float> ArrivalTolerance = new(0.08f);

    private NpcSchedule _schedule;
    private NavMeshAgent _agent;
    private CharacterTime _time;
    private ScheduleEntry _entry;
    private string _routine;
    private GameObject _goal;
    private float _wait;
    private int _epoch, _cycle;
    private bool _failed;

    protected override Status OnStart()
    {
        _failed = false;
        _routine = null;
        _goal = null;
        _wait = 0f;
        _epoch = Rewind.Epoch;
        _cycle = NpcWorld.Instance.Cycle;
        GameObject.TryGetComponent(out _time);
        if (!GameObject.TryGetComponent(out _schedule) || !GameObject.TryGetComponent(out _agent) || State == null)
            return Fail("Needs NpcSchedule, NavMeshAgent and InternalState on this NPC.");
        return OnUpdate();
    }

    protected override Status OnUpdate()
    {
        if (_failed) return Status.Running; // report a bad authored lane once, without a retry/error loop
        if (CharacterTime.World != TimeState.Running || (_time != null && _time.state != TimeState.Running))
            return Status.Running;
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return Fail("Agent is not on its scene NavMesh.");

        bool restored = _epoch != Rewind.Epoch;
        _epoch = Rewind.Epoch;
        if (_cycle != NpcWorld.Instance.Cycle)
        {
            _cycle = NpcWorld.Instance.Cycle;
            _routine = null;
            _goal = null;
        }
        int hour = _schedule.GetCurrentHour();
        if (hour != AdvancingClock.DayOver && _schedule.TryGetEntry(hour, out ScheduleEntry entry))
        {
            if (_routine != State.data.routine || restored)
            {
                _entry = entry;
                _routine = State.data.routine;
                if (_entry.start == null || _entry.target == null) return Fail("Schedule lane needs both start and destination markers.");
                bool alreadyStarted = State.data.startedOn == _routine;
                if (!alreadyStarted)
                {
                    if (!_agent.Warp(_entry.start.transform.position)) return Fail("Cannot place NPC on lane start.");
                    State.data.startedOn = _routine;
                }
                _goal = alreadyStarted && State.data.navigationTargetId == _entry.start.name ? _entry.start : _entry.target;
                _wait = 0f;
                if (!Go()) return Status.Running;
            }
        }
        // DayOver keeps patrolling the last valid lane. Do not invent another world cycle.
        if (_goal == null) return Status.Running;
        if (_wait > 0f)
        {
            _wait = Mathf.Max(0f, _wait - Time.deltaTime);
            SetModes(NavigationState.Idle, InteractState.NoInteract);
            if (_wait <= 0f) Go();
            return Status.Running;
        }
        if (_agent.pathPending) return Status.Running;
        if (_agent.pathStatus != NavMeshPathStatus.PathComplete) return Fail("Lane path is partial or invalid; check endpoints and obstacles.");
        Vector3 offset = _goal.transform.position - GameObject.transform.position;
        offset.y = 0f;
        float tolerance = Mathf.Max(0.01f, ArrivalTolerance.ValueOrDefault(0.08f));
        if (offset.sqrMagnitude > tolerance * tolerance)
        {
            SetModes(NavigationState.Walking, InteractState.NoInteract);
            return Status.Running;
        }
        _agent.ResetPath();
        State.data.arrivedOn = _routine;
        _goal = _goal == _entry.target ? _entry.start : _entry.target;
        State.data.navigationTargetId = _goal.name; // restored with NPC state by the existing rewind system
        _wait = Mathf.Max(0f, TurnaroundSeconds.ValueOrDefault(0.2f));
        SetModes(NavigationState.Idle, InteractState.NoInteract);
        if (_wait <= 0f) Go();
        return Status.Running;
    }

    private bool Go()
    {
        Vector3 destination = _goal.transform.position;
        if (_agent.Raycast(destination, out _))
        {
            Fail("Current lane is obstructed; straight walking cannot be guaranteed.");
            return false;
        }
        State.data.navigationTargetId = _goal.name;
        State.data.arrivedOn = string.Empty;
        if (!_agent.SetDestination(destination))
        {
            Fail("Could not request the lane destination.");
            return false;
        }
        SetModes(NavigationState.Walking, InteractState.NoInteract);
        return true;
    }

    private Status Fail(string reason)
    {
        _failed = true;
        if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.ResetPath();
        SetModes(NavigationState.Idle, InteractState.NoInteract);
        LogFailure(reason, isError: true);
        return Status.Running;
    }

    protected override void OnEnd()
    {
        if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.ResetPath();
        SetModes(NavigationState.Idle, InteractState.NoInteract);
    }
}
