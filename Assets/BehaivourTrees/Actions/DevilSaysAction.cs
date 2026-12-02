using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;

// The Devil interrupts the conversation right where this node sits: time freezes until Skip With is done.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Devil Says", story: "Devil says [Line] as [Type] above [Above] skipped with [SkipWith]", category: "Action", id: "6a05e32a83b74980b1c75c2956b2553c")]
public partial class DevilSaysAction : StateAction, IUsesConversationInteraction
{
    [SerializeReference] public BlackboardVariable<string> Line;
    [SerializeReference] public BlackboardVariable<BubbleType> Type = new(BubbleType.Devil); // Devil, Journal or Basic
    [SerializeReference] public BlackboardVariable<string> AbsorbedJournalTitle; // only used with the Journal type
    [SerializeReference] public BlackboardVariable<Role> Above; // Default: over the player
    [SerializeReference] public BlackboardVariable<SkipAction> SkipWith = new(SkipAction.DefaultSkip);
    [SerializeReference] public BlackboardVariable<float> LengthSeconds = new(0f); // 0: the conversation's seconds speaking
    [SerializeReference] public BlackboardVariable<bool> SimultaneousWithPrevious = new(false);

    private ConversationInteractionModifier m_Interaction;

    public void SetConversationInteraction(ConversationInteractionModifier interaction) => m_Interaction = interaction;
    public ConversationInteractionModifier GetConversationInteraction() => m_Interaction;

    protected override Status OnStart()
    {
        if (m_Interaction == null)
        {
            LogFailure("Devil Says must be under a Conversation Interaction.", isError: true);
            return Status.Failure;
        }

        string text = Line.ValueOrDefault()?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            LogFailure("Devil Says has no Line, so it's skipped.");
            return Status.Success;
        }

        Role owner = State != null ? State.data.characterRole : Role.Default;
        BubbleType type = Type.ValueOrDefault(BubbleType.Devil); // nodes saved before Type have none
        m_Interaction.AddLine(new ConversationLine
        {
            speaker = Role.Devil,
            text = text,
            type = type,
            absorbedJournalTitle = type == BubbleType.Journal ? AbsorbedJournalTitle.ValueOrDefault() : null,
            above = Above.ValueOrDefault(),
            skippableWithAction = SkipWith.ValueOrDefault(),
            seconds = LengthSeconds.ValueOrDefault(),
            conditions = SayAction.LineConditions(this, m_Interaction, owner),
        }, this, SimultaneousWithPrevious.ValueOrDefault());
        return Status.Success;
    }
}
