using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;

// Like Say, but any character can speak the line, for conversations between several NPCs.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say Multi", story: "[Speaker] says [Line] as [Type] [Song] for [LengthSeconds]", category: "Action", id: "c58d2f74600943eab315ac3dae7fc27c")]
public partial class SayMultiAction : StateAction, IUsesConversationInteraction
{
    [SerializeReference] public BlackboardVariable<Role> Speaker; // Default = this NPC
    [SerializeReference] public BlackboardVariable<string> Line;
    [SerializeReference] public BlackboardVariable<BubbleType> Type = new(BubbleType.Basic);
    [SerializeReference] public BlackboardVariable<Song> Song; // only used with the Song type
    [SerializeReference] public BlackboardVariable<string> AbsorbedJournalTitle; // only used with the Journal type
    [SerializeReference] public BlackboardVariable<float> LengthSeconds = new(2.0f);
    [SerializeReference] public BlackboardVariable<bool> BubblePerLine = new(false);
    [SerializeReference] public BlackboardVariable<bool> SimultaneousWithPrevious = new(false);

    private ConversationInteractionModifier m_Interaction;

    public void SetConversationInteraction(ConversationInteractionModifier interaction) => m_Interaction = interaction;
    public ConversationInteractionModifier GetConversationInteraction() => m_Interaction;

    protected override Status OnStart()
    {
        if (m_Interaction == null)
        {
            LogFailure("Say Multi must be under a Conversation Interaction.", isError: true);
            return Status.Failure;
        }

        Role owner = State != null ? State.data.characterRole : Role.Default;
        Role speaker = Speaker.ValueOrDefault() != Role.Default ? Speaker.ValueOrDefault() : owner;
        if (!SayAction.AddLines(this, m_Interaction, speaker, Line.ValueOrDefault(), Type.ValueOrDefault(), Song.ValueOrDefault(), AbsorbedJournalTitle.ValueOrDefault(), LengthSeconds.ValueOrDefault(),
                BubblePerLine.ValueOrDefault(), SimultaneousWithPrevious.ValueOrDefault(), SayAction.LineConditions(this, m_Interaction, owner)))
            LogFailure("Say Multi has the Song type but no Song, so the player can't absorb it.");
        return Status.Success;
    }
}
