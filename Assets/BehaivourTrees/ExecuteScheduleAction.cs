using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Execute Schedule", story: "Execute schedule speaking with [Bubble]", category: "Action", id: "cf13556a043e4f66b69ab7de0e8622c6")]
public partial class ExecuteScheduleAction : StateAction
{
    [SerializeReference] public BlackboardVariable<GameObject> Bubble;

    private const float k_DefaultLineSeconds = 2.5f;
    private const float k_ArriveTolerance = 0.1f;
    private const float k_StoppedSpeed = 0.05f;
    private static readonly Vector3 k_BubbleOffset = new(0f, 2f, 0f);

    private enum Step { WaitingForEntry, Walking, Talking, Interacting }

    private NpcSchedule m_Schedule;
    private NavMeshAgent m_Agent;
    private ScheduleEntry m_Entry;
    private Step m_Step;
    private int m_NextLine;
    private float m_LineTimeLeft;
    private SpeechBubble m_Bubble;

    protected override Status OnStart()
    {
        m_Step = Step.WaitingForEntry;

        if (!GameObject.TryGetComponent(out m_Schedule) || !GameObject.TryGetComponent(out m_Agent))
        {
            LogFailure("Execute Schedule needs an NpcSchedule and a NavMeshAgent on the agent.", isError: true);
            return Status.Failure;
        }
        if (Bubble.Value == null || !Bubble.Value.TryGetComponent<SpeechBubble>(out _))
        {
            LogFailure("Execute Schedule needs the SpeechBubble prefab in Bubble.", isError: true);
            return Status.Failure;
        }

        return OnUpdate();
    }

    protected override Status OnUpdate()
    {
        if (m_Step != Step.WaitingForEntry && !IsStillCurrent()) return Status.Success;

        switch (m_Step)
        {
            case Step.WaitingForEntry:
                if (!TryGetCurrentEntry(out m_Entry)) return Status.Running;
                return StartWalking() ? Status.Running : Status.Failure;
            case Step.Walking:
                return UpdateWalking();
            case Step.Talking:
                return UpdateTalking();
            default:
                // Stays at the target, ready to interact, until the schedule entry ends.
                return Status.Running;
        }
    }

    protected override void OnEnd()
    {
        HideBubble();
        if (m_Step == Step.Walking && m_Agent != null && m_Agent.isOnNavMesh) m_Agent.ResetPath();
        SetModes(NavigationState.Idle, InteractState.NoInteract);
    }

    private bool StartWalking()
    {
        if (!m_Agent.isActiveAndEnabled || !m_Agent.isOnNavMesh)
        {
            LogFailure("NavMeshAgent is not on a NavMesh.", isError: true);
            return false;
        }

        m_Agent.SetDestination(m_Entry.target.transform.position);
        m_Step = Step.Walking;
        SetModes(NavigationState.Walking, InteractState.NoInteract);
        return true;
    }

    private Status UpdateWalking()
    {
        if (m_Agent.pathPending) return Status.Running;
        if (m_Agent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            LogFailure($"No path to {m_Entry.target.name}.", isError: true);
            return Status.Failure;
        }
        if (!PathFinished() && !NearTarget()) return Status.Running;

        m_Step = Step.Talking;
        m_NextLine = 0;
        SetModes(NavigationState.Idle, InteractState.ReadyToInteract);
        return ShowNextLine() ? Status.Running : FinishTalking();
    }

    // Also true at the end of a partial path, when the target itself can't be reached.
    private bool PathFinished() =>
        !m_Agent.hasPath
        || (m_Agent.remainingDistance <= m_Agent.stoppingDistance && m_Agent.velocity.sqrMagnitude < k_StoppedSpeed * k_StoppedSpeed);

    // Ignores height, so a target placed above the floor still counts.
    private bool NearTarget()
    {
        Vector3 offset = m_Entry.target.transform.position - GameObject.transform.position;
        offset.y = 0f;
        return offset.magnitude <= m_Agent.stoppingDistance + k_ArriveTolerance;
    }

    private Status UpdateTalking()
    {
        m_LineTimeLeft -= Time.deltaTime;
        if (m_LineTimeLeft > 0f || ShowNextLine()) return Status.Running;
        return FinishTalking();
    }

    private Status FinishTalking()
    {
        HideBubble();
        m_Step = Step.Interacting;
        SetModes(NavigationState.Idle, InteractState.ReadyToInteract);
        return Status.Running;
    }

    private bool ShowNextLine()
    {
        List<ConversationLine> lines = m_Entry.conversation != null ? m_Entry.conversation.lines : null;
        if (lines == null || m_NextLine >= lines.Count) return false;

        ConversationLine line = lines[m_NextLine++];
        if (m_Bubble == null) m_Bubble = UnityEngine.Object.Instantiate(Bubble.Value).GetComponent<SpeechBubble>();
        m_Bubble.transform.position = GameObject.transform.position + k_BubbleOffset;
        m_Bubble.Show(line);
        m_LineTimeLeft = line.seconds > 0f ? line.seconds : k_DefaultLineSeconds;
        return true;
    }

    private void HideBubble()
    {
        if (m_Bubble != null) UnityEngine.Object.Destroy(m_Bubble.gameObject);
        m_Bubble = null;
    }

    private bool TryGetCurrentEntry(out ScheduleEntry entry) =>
        m_Schedule.TryGetEntry(m_Schedule.GetCurrentHour(), out entry) && entry.target != null;

    private bool IsStillCurrent() =>
        TryGetCurrentEntry(out ScheduleEntry now)
        && now.target == m_Entry.target
        && now.conversation == m_Entry.conversation
        && now.startHour == m_Entry.startHour;

    private void SetModes(NavigationState navigation, InteractState interact)
    {
        if (State == null) return;
        State.data.navigationState = navigation;
        State.data.interactState = interact;
    }
}
