using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using static Unity.Cinemachine.CinemachinePathBase;
using Modifier = Unity.Behavior.Modifier;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Schedule Entry", story: "id [Id] requires [RequiredStoryline] starts at [StartLocation] goes to [DestinationLocation]", category: "Flow", id: "e2d7cb83d213e7cc45b14ef00513ebb9")]
// Its hours come from the Hour above it.
public partial class ScheduleEntryModifier : Modifier
{
    // Rule id used by "When Default CameFrom Is <Id>". The editor keeps it as "<Role>_<Storyline>_<Start>-<End>#<n>" unless Manual Id is on.
    [SerializeReference] public BlackboardVariable<string> Id;
    // The entry only applies while the NPC is in this storyline. Empty: the storyline of the Schedule Entry
    // above, or any storyline at the top level (a fallback routine).
    [SerializeReference] public BlackboardVariable<StorylineAsset> RequiredStoryline;
    [SerializeReference] public BlackboardVariable<int> MinPhase;
    // Wins over every entry with a lower Priority that also applies, whatever storylines they check: e.g. 1 for an
    // override, -1 for a fallback any other entry beats. 0: the Priority of the Schedule Entry above, if any.
    [SerializeReference] public BlackboardVariable<int> Priority;
    // Where the NPC is teleported when this entry begins, if Teleport To Start is on, e.g. to place it when the game
    // starts in a later chapter. Empty: the start location of the Schedule Entry above, if any.
    [SerializeReference] public BlackboardVariable<NavigationTargetAsset> StartLocation;
    // Where the NPC walks to and stays. Empty: the destination of the Schedule Entry above, or at the top level
    // it stays where it is (at the start location, if it's teleported there).
    [SerializeReference] public BlackboardVariable<NavigationTargetAsset> DestinationLocation;
    // On: Id is typed by hand and the editor leaves it alone.
    [SerializeReference] public BlackboardVariable<bool> ManualId;
    // On: when this entry begins, the NPC is teleported to its Start Location (its own or the one above), unless it's
    // already there. Each entry decides for itself.
    [SerializeReference] public BlackboardVariable<bool> TeleportToStart;
    // charater sprite is visible
    [SerializeReference] public BlackboardVariable<bool> Visible = new(true);
    // once arrived it's teleported here out of sight, and back to the destination before its next entry
    [SerializeReference] public BlackboardVariable<NavigationTargetAsset> HideAtLocation;

    private Role m_Owner;
    private string m_RuleId;
    private InternalState m_State;
    private GameObject m_Start;          // the scene objects the locations point at
    private GameObject m_Destination;
    private GameObject m_HideAt;
    private Conversation m_Conversation;  // set by a Conversation Interaction below this node
    [NonSerialized] private ConversationInteractionModifier m_Interaction; // the entry holds one conversation, so one interaction; refers back to it
    private bool m_Added;                  // if the graph restarts, don't add the entry twice

    private int m_AddedCycle = -1;

    // This entry's own copy of the NPC's state; a nested Schedule Entry starts from a copy of it.
    public InternalStateData InitialState { get; private set; }

    internal Role Owner => m_Owner;

    public void SetConversation(Conversation conversation) => m_Conversation = conversation;

    // False when another Conversation Interaction is already under this entry.
    internal bool ClaimInteraction(ConversationInteractionModifier interaction)
    {
        if (m_Interaction != null && m_Interaction != interaction) return false;
        m_Interaction = interaction;
        return true;
    }

    public void ModifyInitialState(StatePattern pattern)
    {
        InitialState = pattern.ApplyTo(InitialState);
        m_State.data = pattern.ApplyTo(m_State.data);
    }

    protected override Status OnStart()
    {
        if (m_Added && m_AddedCycle == NpcWorld.Instance.Cycle) return Status.Success;
        if (!GameObject.TryGetComponent(out NpcSchedule schedule))
        {
            LogFailure("Agent has no NpcSchedule.", isError: true);
            return Status.Failure;
        }
        m_Owner = schedule.role;
        schedule.followsRules = true;
        if (NodeContext.FindAbove<HourModifier>(this) == null)
            LogFailure("Schedule Entry has no Hour above it, so it has no hours and never applies.");
        if (!GameObject.TryGetComponent(out m_State)) m_State = GameObject.AddComponent<InternalState>();
        m_State.data.characterRole = m_Owner;
        NpcWorld.Instance.Register(m_State);
        m_RuleId ??= ResolveRuleId(); // before the nodes below ask for it

        ScheduleEntryModifier outer = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        InitialState = outer != null ? outer.InitialState.Clone() : m_State.data.Clone();

        if (!TryFind(StartLocation.ValueOrDefault(), out m_Start) || !TryFind(DestinationLocation.ValueOrDefault(), out m_Destination)
            || !TryFind(HideAtLocation.ValueOrDefault(), out m_HideAt))
        {
            m_Added = true; // report a bad location once, not every time the graph restarts
            m_AddedCycle = NpcWorld.Instance.Cycle; // to only rebuild graph once per cycle
            return Status.Failure;
        }

        NodeContext.HandDown<IUsesScheduleEntry>(this, user => user.SetScheduleEntry(this)); // before any node below runs
        return Child == null ? AddToSchedule(Status.Success) : Finish(StartNode(Child));
    }

    // An empty location is fine: the entry then uses the one of the Schedule Entry above it.
    private bool TryFind(NavigationTargetAsset location, out GameObject target)
    {
        target = null;
        if (location == null || location.TryFind(GameObject.scene, out target)) return true;
        LogFailure($"No NavigationTarget named '{location.Id}' in the loaded scenes.", isError: true);
        return false;
    }

    protected override Status OnUpdate() => Finish(Child.CurrentStatus);

    // Wait for the nodes below to add their lines, then add the finished entry.
    private Status Finish(Status childStatus) =>
        childStatus is Status.Success or Status.Failure ? AddToSchedule(childStatus) : Status.Waiting;

    private Status AddToSchedule(Status result)
    {
        ScheduleEntry entry = Resolve();
        entry.conversation = m_Conversation;

        string storyline = ResolveStoryline();
        var conditions = NodeContext.ConditionsAbove(this);
        if (storyline.Length > 0)
            conditions.Add(new StateCondition { who = Role.Default, pattern = new StatePattern { storyline = storyline} });

        NpcWorld.Instance.AddRule(new Rule
        {
            id = RuleId,
            owner = m_Owner,
            priority = ResolvePriority(),
            conditions = conditions,
            entry = entry,
        });
        m_Added = true;
        m_AddedCycle = NpcWorld.Instance.Cycle;
        return result;
    }

    // The id the NPC's routine is set to while it follows this entry.
    internal string RuleId => m_RuleId;

    private string ResolveRuleId()
    {
        string typed = Id.ValueOrDefault()?.Trim();
        if (!string.IsNullOrEmpty(typed)) return typed;
        ScheduleEntry hours = Resolve();
        return ScheduleEntryIds.Next(ScheduleEntryIds.Key(m_Owner.ToString(), ResolveStoryline(), hours.startHour, hours.endHour));
    }

    // Song reactions under this entry only apply while the NPC follows it.
    internal StateCondition WhileFollowing =>
        new() { who = Role.Default, pattern = new StatePattern { routine = RuleId } };

    internal int ResolvePriority()
    {
        int own = Priority.ValueOrDefault();
        if (own != 0) return own;
        ScheduleEntryModifier outer = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        return outer != null ? outer.ResolvePriority() : 0;
    }

    internal string ResolveStoryline()
    {
        string own = RequiredStoryline.StorylineId();
        if (!string.IsNullOrEmpty(own)) return own;
        ScheduleEntryModifier outer = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        return outer != null ? outer.ResolveStoryline() : string.Empty;
    }

    // This node's values. The hours come from the Hour above; anything else left at 0 or empty is taken from the
    // Schedule Entry above it.
    internal ScheduleEntry Resolve()
    {
        HourModifier hours = NodeContext.FindAbove<HourModifier>(this);
        var entry = new ScheduleEntry
        {
            startHour = hours != null ? hours.StartHour : 0,
            endHour = hours != null ? hours.EndHour : 0,
            minPhase = MinPhase.ValueOrDefault(),
            start = m_Start,
            teleportToStart = TeleportToStart.ValueOrDefault(), // not inherited
            target = m_Destination,
            hideAt = m_HideAt,
            appearance = Visible.ValueOrDefault(true) ? PhysicalAppearance.Visible : PhysicalAppearance.Invisible
        };
        (entry.waitSeconds, entry.missesIfWaiting) = NodeContext.WaitAbove(this);

        ScheduleEntryModifier outer = NodeContext.FindAbove<ScheduleEntryModifier>(this);
        if (outer == null) return entry;

        ScheduleEntry inherited = outer.Resolve();
        if (entry.minPhase == 0) entry.minPhase = inherited.minPhase;
        if (entry.start == null) entry.start = inherited.start;
        if (entry.target == null) entry.target = inherited.target;
        if (entry.hideAt == null) entry.hideAt = inherited.hideAt;
        return entry;
    }
}
