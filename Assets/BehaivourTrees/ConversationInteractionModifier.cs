using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;
using Object = UnityEngine.Object;

// Runs its children in order like a Sequence, then hands the finished conversation to the Schedule Entry above.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "New Conversation Interaction", story: "ConversationId[ConversationId] or [ConversationObject]", category: "Flow", id: "24279c22a077ea02a4a616f28ee440ec")]
public partial class ConversationInteractionModifier : InOrderComposite, IUsesScheduleEntry
{
    [SerializeReference] public BlackboardVariable<string> ConversationId;
    // Optional starting lines; it's copied, so the asset itself is never changed.
    [SerializeReference] public BlackboardVariable<Conversation> ConversationObject;
    // Set on this NPC and the conversation's other speakers when it doesn't reach its destination, or they don't all
    // arrive, before the Schedule Entry's hours end. Empty: nothing is set.
    [SerializeReference] public BlackboardVariable<StorylineAsset> StorylineIfMissed;
    // One Shot: once the player has heard it to the end, the NPC no longer offers it (nor a copy with its Conversation Id).
    [SerializeReference] public BlackboardVariable<ConversationRepeat> Repeat = new(ConversationRepeat.Looping);
    // On: until it's heard, it starts by itself, as if the player had pressed Q, once the NPC is ready to interact and on
    // screen and no other conversation is running. After that, Repeat decides if Q can play it again.
    [SerializeReference] public BlackboardVariable<bool> AutoStarts = new(false);

    private ScheduleEntryModifier m_ScheduleEntry;
    private Conversation m_Conversation;
    private InteractionWait m_Wait; // what the Set nodes below wait for

    private AutomaticConversation m_AutoChatter;
    private bool m_LastLineCanReply;

    public void SetScheduleEntry(ScheduleEntryModifier entry) => m_ScheduleEntry = entry;
    public ScheduleEntryModifier GetScheduleEntry() => m_ScheduleEntry;

    // From an On Song below; applied once every line is added, so it's the conversation's real last line.
    public void MakeLastLineCanReply() => m_LastLineCanReply = true;

    internal void AddDelayedEffect(DelayedEffect effect) => m_Wait.effects.Add(effect);

    internal void AddChatterWait(ChatterWait chatter) => m_Wait.chatter.Add(chatter);

    // Each added line is its own step, after any lines from the Conversation Object.
    public void AddLine(ConversationLine line)
    {
        var lines = m_Conversation.lines;
        line.step = lines.Count == 0 ? 0 : lines[lines.Count - 1].step + 1;
        lines.Add(line);
    }

     public void AddAutoChatter(AutomaticLine line)
    {
        var lines = m_AutoChatter.lines;
        // line.step = lines.Count == 0 ? 0 : lines[lines.Count - 1].step + 1;
        lines.Add(line);
    }


    protected override Status OnStart()
    {
        if (m_ScheduleEntry == null)
        {
            LogFailure("Conversation Interaction must be under a Schedule Entry.", isError: true);
            return Status.Failure;
        }

        if (!m_ScheduleEntry.ClaimInteraction(this))
            LogFailure("A Schedule Entry holds one conversation, so only the last Conversation Interaction under it is used.", isError: true);

        m_LastLineCanReply = false;
        Conversation start = ConversationObject.ValueOrDefault();
        m_Conversation = start != null ? Object.Instantiate(start) : ScriptableObject.CreateInstance<Conversation>();
        string id = ConversationId.ValueOrDefault();
        if (!string.IsNullOrWhiteSpace(id)) m_Conversation.id = id.Trim();
        StorylineAsset missed = StorylineIfMissed.ValueOrDefault();
        if (missed != null) m_Conversation.storylineIfMissed = missed;
        m_Conversation.oneShot = Repeat.ValueOrDefault() == ConversationRepeat.OneShot;
        m_Conversation.autoStarts = AutoStarts.ValueOrDefault();
        m_Conversation.requirements = NodeContext.RequirementsOf(this);

        ScheduleEntry hours = m_ScheduleEntry.Resolve();
        m_Wait = new InteractionWait
        {
            owner = m_ScheduleEntry.Owner,
            entryId = m_ScheduleEntry.RuleId,
            startHour = hours.startHour,
            endHour = hours.endHour,
        };

        NodeContext.HandDown<IUsesConversationInteraction>(this, user => user.SetConversationInteraction(this));
        return RunChildren();
    }

    protected override Status Finished(Status result)
    {
        var lines = m_Conversation.lines;
        if (m_LastLineCanReply && lines.Count > 0)
        {
            ConversationLine last = lines[lines.Count - 1];
            last.type = BubbleType.CanReply;
            lines[lines.Count - 1] = last;
        }
        if (lines.Count == 0)
        {
            Object.Destroy(m_Conversation);
            m_Conversation = null;
        }
        m_ScheduleEntry.SetConversation(m_Conversation);
        StartWait();
        return result;
    }

    private void StartWait()
    {
        if (m_Wait.effects.Count == 0) return;
        m_Wait.conversation = m_Conversation;
        if (m_Conversation == null && m_Wait.chatter.Count == 0)
        {
            LogFailure("Conversation Interaction has no lines and no Say Auto that ends, so the Set nodes under it apply now.");
            NpcWorld.Instance.ApplyDelayed(m_Wait);
            return;
        }
        NpcWorld.Instance.AddWait(m_Wait);
    }
}
