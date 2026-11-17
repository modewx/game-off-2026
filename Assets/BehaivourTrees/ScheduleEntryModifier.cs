using System;
using Unity.Behavior;
using UnityEngine;
using Modifier = Unity.Behavior.Modifier;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Schedule Entry", story: "From [StartHour] to [EndHour] at [Target]", category: "Flow", id: "e2d7cb83d213e7cc45b14ef00513ebb9")]
public partial class ScheduleEntryModifier : Modifier
{
    [SerializeReference] public BlackboardVariable<int> StartHour;
    [SerializeReference] public BlackboardVariable<int> EndHour;
    [SerializeReference] public BlackboardVariable<int> MinPhase;
    // Name of a scene object with a NavigationTarget, e.g. "Throne_Navigate_King".
    // Leave empty to use the target of the Schedule Entry above this one.
    [SerializeReference] public BlackboardVariable<string> Target;
    [SerializeReference] public BlackboardVariable<Song> AdvanceSong;

    private NpcSchedule m_Schedule;
    private GameObject m_Target;          // the object found from the Target name
    private Conversation m_Conversation;  // the nodes below add their lines to this
    private bool m_Added;                  // if the graph restarts, don't add the entry twice

    public void AddLine(ConversationLine line) => m_Conversation.lines.Add(line);

    protected override Status OnStart()
    {
        if (m_Added) return Status.Success;
        if (!GameObject.TryGetComponent(out m_Schedule))
        {
            LogFailure("Agent has no NpcSchedule.", isError: true);
            return Status.Failure;
        }

        if (!TryFindTarget(Target.Value, out m_Target))
        {
            m_Added = true; // report a bad name once, not every time the graph restarts
            LogFailure($"No NavigationTarget named '{Target.Value}' in the loaded scenes.", isError: true);
            return Status.Failure;
        }

        m_Conversation = ScriptableObject.CreateInstance<Conversation>();
        GiveTo(Child); // before any node below runs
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

    // Hands this entry to every node below that implements IUsesScheduleEntry.
    // Stops at a nested Schedule Entry, which hands down its own.
    private void GiveTo(Node node)
    {
        if (node == null || node is ScheduleEntryModifier) return;
        if (node is IUsesScheduleEntry user) user.SetScheduleEntry(this);

        switch (node)
        {
            case Composite composite:
                foreach (Node child in composite.Children) GiveTo(child);
                break;
            case Modifier modifier:
                GiveTo(modifier.Child);
                break;
            case Join join:
                GiveTo(join.Child);
                break;
        }
    }

    protected override Status OnUpdate() => Finish(Child.CurrentStatus);

    // Wait for the nodes below to add their lines, then add the finished entry.
    private Status Finish(Status childStatus) =>
        childStatus is Status.Success or Status.Failure ? AddToSchedule(childStatus) : Status.Waiting;

    private Status AddToSchedule(Status result)
    {
        if (m_Conversation.lines.Count == 0)
        {
            UnityEngine.Object.Destroy(m_Conversation);
            m_Conversation = null; // your runner and SongMenu already skip entries with no conversation
        }

        ScheduleEntry entry = Resolve();
        entry.conversation = m_Conversation;
        m_Schedule.entries.Add(entry);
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
