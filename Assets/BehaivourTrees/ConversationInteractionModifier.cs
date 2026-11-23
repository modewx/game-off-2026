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
    // Only used when Say Multi adds lines for other characters: the storyline set on everyone if they aren't all
    // there before the Schedule Entry's hours end (empty: "Missed_<ConversationId>").
    [SerializeReference] public BlackboardVariable<StorylineAsset> StorylineIfMissed;

    private ScheduleEntryModifier m_ScheduleEntry;
    private Conversation m_Conversation;

    private AutomaticConversation m_AutoChatter;
    private bool m_LastLineCanReply;

    public void SetScheduleEntry(ScheduleEntryModifier entry) => m_ScheduleEntry = entry;
    public ScheduleEntryModifier GetScheduleEntry() => m_ScheduleEntry;

    // From an On Song below; applied once every line is added, so it's the conversation's real last line.
    public void MakeLastLineCanReply() => m_LastLineCanReply = true;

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

        m_LastLineCanReply = false;
        Conversation start = ConversationObject.ValueOrDefault();
        m_Conversation = start != null ? Object.Instantiate(start) : ScriptableObject.CreateInstance<Conversation>();
        string id = ConversationId.ValueOrDefault(), missed = StorylineIfMissed.StorylineId();
        if (!string.IsNullOrWhiteSpace(id)) m_Conversation.id = id.Trim();
        if (!string.IsNullOrWhiteSpace(missed)) m_Conversation.missedStoryline = missed.Trim();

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
        return result;
    }
}
