using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Execute Schedule", story: "Execute schedule", category: "Action", id: "cf13556a043e4f66b69ab7de0e8622c6")]
public partial class ExecuteScheduleAction : StateAction
{
    // On: arrived within the agent's radius of the target, even while repathing, so NPCs sent to the same spot don't push each other forever.
    [SerializeReference] public BlackboardVariable<bool> UseNavmeshAgentRadiusToDetermineArrive = new(true);
    // Which roles don't walk on the NavMesh but are placed exactly at their Start Location and Destination, e.g. the Devil.
    // Empty: every NPC walks.
    [SerializeReference] public BlackboardVariable<NpcNavMeshSettings> NavMeshSettings;

    private const float k_ArriveTolerance = 0.1f;
    private const float k_ArriveRadiusEpsilon = 0.1f;
    private const float k_StoppedSpeed = 0.05f;
    private const float k_HiddenReach = 1f;

    private enum Step { WaitingForEntry, Walking, WaitingForSpeakers, WaitingToInteract, Interacting }

    private NpcSchedule m_Schedule;
    private NavMeshAgent m_Agent;
    private bool m_UseNavMesh;
    private ScheduleEntry m_Entry;
    private ScheduleEntry m_Hidden; // the entry it went out of sight for, until it comes back
    private Step m_Step;
    private List<Role> m_OtherSpeakers;
    private int m_Epoch;

    protected override Status OnStart()
    {
        m_Step = Step.WaitingForEntry;
        m_Epoch = Rewind.Epoch;

        if (!GameObject.TryGetComponent(out m_Schedule))
        {
            LogFailure("Execute Schedule needs an NpcSchedule on the agent.", isError: true);
            return Status.Failure;
        }
        NpcNavMeshSettings settings = NavMeshSettings.ValueOrDefault();
        m_UseNavMesh = settings == null || settings.UsesNavMesh(m_Schedule.role);
        bool hasAgent = GameObject.TryGetComponent(out m_Agent);
        if (m_UseNavMesh && !hasAgent)
        {
            LogFailure($"Execute Schedule needs a NavMeshAgent on the agent, unless its NavMesh Settings list {m_Schedule.role}.", isError: true);
            return Status.Failure;
        }
        if (hasAgent) m_Agent.enabled = m_UseNavMesh;

        return OnUpdate();
    }

    protected override Status OnUpdate()
    {
        if (CharacterTime.World == TimeState.Rewinding) return Status.Running;
        if (m_Epoch != Rewind.Epoch)
        {
            // rewound: walks the rest of the way from where it was put back
            m_Epoch = Rewind.Epoch;
            m_Step = Step.WaitingForEntry;
        }
        // Only the entry's hours running out while it's still walking there, or waiting for the other speakers, is a missed
        // conversation; a storyline change just replaces the entry. Checked before the next entry is picked, so the missed
        // storyline picks it.
        bool stillGoing = (m_Step == Step.Walking && m_Entry.target != null) || m_Step == Step.WaitingForSpeakers
                          || (m_Step == Step.WaitingToInteract && m_Entry.conversation != null && m_Entry.conversation.missesIfWaiting);
        if (stillGoing && !m_Entry.Covers(m_Schedule.GetCurrentHour()))
        {
            MissMeeting();
            return Status.Success;
        }
        if (m_Step != Step.WaitingForEntry && !IsStillCurrent()) return Status.Success;

        switch (m_Step)
        {
            case Step.WaitingForEntry:
                if (!TryGetCurrentEntry(out m_Entry)) return Status.Running;
                return StartWalking() ? Status.Running : Status.Failure;
            case Step.Walking:
                return UpdateWalking();
            case Step.WaitingForSpeakers:
                return UpdateWaitingForSpeakers();
            case Step.WaitingToInteract:
                return UpdateWaitingToInteract();
            default:
                // Stays at the target, ready to interact, until the schedule entry ends. After a switch to another rule with
                // this same entry, which NpcWorld marks as not ready, it's ready and arrived again.
                if (State != null) State.data.interactState = InteractState.ReadyToInteract;
                MarkArrived();
                return Status.Running;
        }
    }

    protected override void OnEnd()
    {
        if (m_Step == Step.Walking && m_Agent != null && m_Agent.isOnNavMesh) m_Agent.ResetPath();
        SetModes(NavigationState.Idle, InteractState.NoInteract);
    }

    private bool StartWalking()
    {
        bool setOff = State == null || State.data.startedOn != State.data.routine;
        if (State != null) State.data.startedOn = State.data.routine;
        ComeBack();
        if (!m_UseNavMesh)
        {
            if (m_Entry.start != null && m_Entry.teleportToStart && setOff) GameObject.transform.position = m_Entry.start.transform.position;
            if (m_Entry.target != null) GameObject.transform.position = m_Entry.target.transform.position;
            m_Step = Step.Walking;
            SetModes(NavigationState.Idle, InteractState.NoInteract);
            return true;
        }
        if (!m_Agent.isActiveAndEnabled || !m_Agent.isOnNavMesh)
        {
            LogFailure("NavMeshAgent is not on a NavMesh.", isError: true);
            return false;
        }

        if (m_Entry.start != null && m_Entry.teleportToStart && setOff && !AtStart()
            && !m_Agent.Warp(m_Entry.start.transform.position))
            LogFailure($"Couldn't teleport to {m_Entry.start.name}: it isn't near the NavMesh.");
        m_Step = Step.Walking;
        if (m_Entry.target == null)
        {
            // No destination: it stays where it is.
            m_Agent.ResetPath();
            SetModes(NavigationState.Idle, InteractState.NoInteract);
            return true;
        }
        m_Agent.SetDestination(m_Entry.target.transform.position);
        SetModes(NavigationState.Walking, InteractState.NoInteract);
        return true;
    }

    private Status UpdateWalking()
    {
        if (m_UseNavMesh && m_Entry.target != null && !(ArriveWithinRadius && NearTarget()))
        {
            if (m_Agent.pathPending) return Status.Running;
            if (m_Agent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                LogFailure($"No path to {m_Entry.target.name}.", isError: true);
                return Status.Failure;
            }
            if (!PathFinished() && !NearTarget()) return Status.Running;
        }

        MarkArrived();
        Hide();
        m_OtherSpeakers = NpcWorld.OtherSpeakers(m_Entry.conversation, m_Schedule.role);
        if (m_OtherSpeakers.Count > 0)
        {
            m_Step = Step.WaitingForSpeakers;
            SetModes(NavigationState.Idle, InteractState.NoInteract);
            return UpdateWaitingForSpeakers();
        }
        return BecomeReady();
    }

    // Say Autos set to start On Arrival start now (see AutomaticChatter).
    private void MarkArrived()
    {
        if (State == null || State.data.arrivedOn == State.data.routine) return;
        State.data.arrivedOn = State.data.routine;
        State.data.arrivedAt = AdvancingClock.Instance.Seconds;
    }

    // out of sight at Hide At, e.g. behind a door; off the NavMesh it stays at the target, still invisible
    private void Hide()
    {
        if (m_Entry.hideAt == null || m_Entry.target == null) return;
        if (State != null) State.data.physicalAppearance = PhysicalAppearance.Invisible;
        if (Teleport(m_Entry.hideAt.transform.position)) m_Hidden = m_Entry;
        else LogFailure($"Couldn't hide at {m_Entry.hideAt.name}: it isn't near the NavMesh, so it stays at {m_Entry.target.name}.");
    }

    // back from where it hid to the target it hid from, before walking on; a new entry's Visible already applies
    private void ComeBack()
    {
        if (m_Hidden.hideAt == null) return;
        Vector3 offset = m_Hidden.hideAt.transform.position - GameObject.transform.position;
        offset.y = 0f;
        if (offset.magnitude <= k_HiddenReach && !Teleport(m_Hidden.target.transform.position))
            LogFailure($"Couldn't come back to {m_Hidden.target.name} from {m_Hidden.hideAt.name}.");
        m_Hidden = default;
    }

    private bool Teleport(Vector3 to)
    {
        if (m_UseNavMesh) return m_Agent.Warp(to);
        GameObject.transform.position = to;
        return true;
    }

    // Also true at the end of a partial path, when the target itself can't be reached.
    private bool PathFinished() =>
        !m_Agent.hasPath
        || (m_Agent.remainingDistance <= m_Agent.stoppingDistance && m_Agent.velocity.sqrMagnitude < k_StoppedSpeed * k_StoppedSpeed);

    // Ignores height, so a target placed above the floor still counts.
    // Within the agent's radius of the start location, ignoring height: no need to teleport.
    private bool AtStart()
    {
        Vector3 offset = m_Entry.start.transform.position - GameObject.transform.position;
        offset.y = 0f;
        return offset.magnitude <= m_Agent.radius + k_ArriveRadiusEpsilon;
    }

    private bool NearTarget()
    {
        Vector3 offset = m_Entry.target.transform.position - GameObject.transform.position;
        offset.y = 0f;
        float tolerance = ArriveWithinRadius ? m_Agent.radius + k_ArriveRadiusEpsilon : k_ArriveTolerance;
        return offset.magnitude <= m_Agent.stoppingDistance + tolerance;
    }

    private bool ArriveWithinRadius => UseNavmeshAgentRadiusToDetermineArrive.ValueOrDefault(true);

    // A conversation with other speakers plays when the player listens, once everyone is here. If they aren't all here
    // before the entry's hours end, the meeting is missed (see OnUpdate).
    private Status UpdateWaitingForSpeakers() =>
        m_OtherSpeakers.TrueForAll(IsNearby) ? BecomeReady() : Status.Running;

    private bool IsNearby(Role role) =>
        NpcWorld.Instance.TryGetNpc(role, out InternalState npc)
        && Vector3.Distance(npc.transform.position, GameObject.transform.position) <= NpcWorld.MeetingRadius;

    private void MissMeeting() => NpcWorld.Instance.Miss(m_Schedule.role, m_Entry.conversation,
        m_Step == Step.Walking ? $"didn't reach {m_Entry.target.name}"
        : m_Step == Step.WaitingForSpeakers ? "the other speakers didn't arrive" : "the Wait before it hadn't ended");

    private Status BecomeReady()
    {
        m_Step = Step.WaitingToInteract;
        SetModes(NavigationState.Idle, InteractState.NoInteract);
        return UpdateWaitingToInteract();
    }

    // the Waits above its Conversation Interaction count from arriving
    private Status UpdateWaitingToInteract()
    {
        float wait = m_Entry.conversation != null ? m_Entry.conversation.waitSeconds : 0f;
        if (State != null && AdvancingClock.Instance.Seconds < State.data.arrivedAt + wait) return Status.Running;
        m_Step = Step.Interacting;
        SetModes(NavigationState.Idle, InteractState.ReadyToInteract);
        return Status.Running;
    }

    private bool TryGetCurrentEntry(out ScheduleEntry entry) =>
        m_Schedule.TryGetEntry(m_Schedule.GetCurrentHour(), out entry);

    private bool IsStillCurrent() =>
        TryGetCurrentEntry(out ScheduleEntry now)
        && now.target == m_Entry.target
        && now.conversation == m_Entry.conversation
        && now.startHour == m_Entry.startHour;
}
