using System;
using Unity.Behavior;
using UnityEngine;
using Modifier = Unity.Behavior.Modifier;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Schedule Entry", story: "[Id] from [StartHour] to [EndHour] at [Target]", category: "Flow", id: "e2d7cb83d213e7cc45b14ef00513ebb9")]
public partial class ScheduleEntryModifier : Modifier
{
    // Rule id used by "When Default CameFrom Is <Id>". Leave empty for "<Target>@<StartHour>-<EndHour>".
    [SerializeReference] public BlackboardVariable<string> Id;
    [SerializeReference] public BlackboardVariable<int> StartHour;
    [SerializeReference] public BlackboardVariable<int> EndHour;
    [SerializeReference] public BlackboardVariable<int> MinPhase;
    // Name of a scene object with a NavigationTarget, e.g. "Throne_Navigate_King".
    // Leave empty to use the target of the Schedule Entry above this one.
    [SerializeReference] public BlackboardVariable<string> Target;
    [SerializeReference] public BlackboardVariable<Song> AdvanceSong;

    private Role m_Owner;
    private InternalState m_State;
    private GameObject m_Target;         // the object found from the Target name
    private Conversation m_Conversation;  // set by a Conversation Interaction below this node
    private bool m_Added;                  // if the graph restarts, don't add the entry twice

    // This entry's own copy of the NPC's state; a nested Schedule Entry starts from a copy of it.
    public InternalStateData InitialState { get; private set; }

    public void SetConversation(Conversation conversation) => m_Conversation = conversation;

    public void ModifyInitialState(StatePattern pattern)
    {
        InitialState = pattern.ApplyTo(InitialState);
        m_State.data = pattern.ApplyTo(m_State.data);
    }

    protected override Status OnStart()
    {
        if (m_Added) return Status.Success;
        if (!GameObject.TryGetComponent(out NpcSchedule schedule))
        {
            LogFailure("Agent has no NpcSchedule.", isError: true);
            return Status.Failure;
        }
        m_Owner = schedule.role;
        if (!GameObject.TryGetComponent(out m_State)) m_State = GameObject.AddComponent<InternalState>();
        m_State.data.characterRole = m_Owner;
        NpcWorld.Instance.Register(m_State);

        ScheduleEntryModifier outer = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        InitialState = outer != null ? outer.InitialState.Clone() : m_State.data.Clone();

        if (!TryFindTarget(Target.Value, out m_Target))
        {
            m_Added = true; // report a bad name once, not every time the graph restarts
            LogFailure($"No NavigationTarget named '{Target.Value}' in the loaded scenes.", isError: true);
            return Status.Failure;
        }

        NodeContext.HandDown<IUsesScheduleEntry>(this, user => user.SetScheduleEntry(this)); // before any node below runs
        return Child == null ? AddToSchedule(Status.Success) : Finish(StartNode(Child));
    }

    // Finds the scene object with a NavigationTarget whose name matches.
    // An empty name is fine: the entry then uses the target of the Schedule Entry above it.
    private bool TryFindTarget(string targetName, out GameObject target)
    {
        target = null;
        if (string.IsNullOrWhiteSpace(targetName)) return true;

        targetName = targetName.Trim();
        foreach (NavigationTarget candidate in UnityEngine.Object.FindObjectsByType<NavigationTarget>(FindObjectsInactive.Include))
        {
            if (candidate.name != targetName) continue;
            target = candidate.gameObject;
            if (target.scene == GameObject.scene) return true; // prefer one in the NPC's own scene
        }
        return target != null;
    }

    protected override Status OnUpdate() => Finish(Child.CurrentStatus);

    // Wait for the nodes below to add their lines, then add the finished entry.
    private Status Finish(Status childStatus) =>
        childStatus is Status.Success or Status.Failure ? AddToSchedule(childStatus) : Status.Waiting;

    private Status AddToSchedule(Status result)
    {
        ScheduleEntry entry = Resolve();
        entry.conversation = m_Conversation;
        NpcWorld.Instance.AddRule(new Rule
        {
            id = string.IsNullOrWhiteSpace(Id.Value) ? $"{Target.Value}@{entry.startHour}-{entry.endHour}" : Id.Value.Trim(),
            owner = m_Owner,
            conditions = NodeContext.AllAbove<WhenModifier>(this).ConvertAll(w => w.Condition),
            entry = entry,
        });
        m_Added = true;
        return result;
    }

    // This node's values. Anything left at 0 or empty is taken from the Schedule Entry above it.
    internal ScheduleEntry Resolve()
    {
        var entry = new ScheduleEntry
        {
            startHour = StartHour.Value,
            endHour = EndHour.Value,
            minPhase = MinPhase.Value,
            target = m_Target,
            advanceSong = AdvanceSong.Value,
        };

        ScheduleEntryModifier outer = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        if (outer == null) return entry;

        ScheduleEntry inherited = outer.Resolve();
        if (entry.endHour == 0) { entry.startHour = inherited.startHour; entry.endHour = inherited.endHour; }
        if (entry.minPhase == 0) entry.minPhase = inherited.minPhase;
        if (entry.target == null) entry.target = inherited.target;
        if (entry.advanceSong == null) entry.advanceSong = inherited.advanceSong;
        return entry;
    }
}
