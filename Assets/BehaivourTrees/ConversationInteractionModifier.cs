using System;
using Unity.Behavior;
using UnityEngine;
using Modifier = Unity.Behavior.Modifier;
using Unity.Properties;
using Object = UnityEngine.Object;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "New Conversation Interaction", story: "ConversationId[ConversationId] or [ConversationObject]", category: "Flow", id: "24279c22a077ea02a4a616f28ee440ec")]
public partial class ConversationInteractionModifier : Modifier, IUsesScheduleEntry
{
    [SerializeReference] public BlackboardVariable<string> ConversationId;
    // Optional starting lines; it's copied, so the asset itself is never changed.
    [SerializeReference] public BlackboardVariable<Conversation> ConversationObject;
    // Only used when Say Multi adds lines for other characters: how long to wait for them to arrive,
    // and the storyline set on everyone if they don't (empty: "Missed_<ConversationId>").
    [SerializeReference] public BlackboardVariable<float> WaitSeconds = new(30f);
    [SerializeReference] public BlackboardVariable<string> MissedStoryline;

    private ScheduleEntryModifier m_ScheduleEntry;
    private Conversation m_Conversation;

    public void SetScheduleEntry(ScheduleEntryModifier entry) => m_ScheduleEntry = entry;
    public ScheduleEntryModifier GetScheduleEntry() => m_ScheduleEntry;

    public void AddLine(ConversationLine line) => m_Conversation.lines.Add(line);

    protected override Status OnStart()
    {
        if (m_ScheduleEntry == null)
        {
            LogFailure("Conversation Interaction must be under a Schedule Entry.", isError: true);
            return Status.Failure;
        }

        Conversation start = ConversationObject.ValueOrDefault();
        m_Conversation = start != null ? Object.Instantiate(start) : ScriptableObject.CreateInstance<Conversation>();
        string id = ConversationId.ValueOrDefault(), missed = MissedStoryline.ValueOrDefault();
        if (!string.IsNullOrWhiteSpace(id)) m_Conversation.id = id.Trim();
        m_Conversation.waitSeconds = WaitSeconds.ValueOrDefault(30f);
        if (!string.IsNullOrWhiteSpace(missed)) m_Conversation.missedStoryline = missed.Trim();

        NodeContext.HandDown<IUsesConversationInteraction>(this, user => user.SetConversationInteraction(this));
        return Child == null ? GiveToScheduleEntry(Status.Success) : Finish(StartNode(Child));
    }

    protected override Status OnUpdate() => Finish(Child.CurrentStatus);

    private Status Finish(Status childStatus) =>
        childStatus is Status.Success or Status.Failure ? GiveToScheduleEntry(childStatus) : Status.Waiting;

    private Status GiveToScheduleEntry(Status result)
    {
        if (m_Conversation.lines.Count == 0)
        {
            Object.Destroy(m_Conversation);
            m_Conversation = null;
        }
        m_ScheduleEntry.SetConversation(m_Conversation);
        return result;
    }
}
