using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say", story: "[Npc] Says [Line] as [Type] for [LengthSeconds]", category: "Action", id: "869b57fd082ed81e2e256244f06f52be")]
public partial class SayAction : StateAction, IUsesConversationInteraction
{
    [SerializeReference] public BlackboardVariable<string> Line;
    [SerializeReference] public BlackboardVariable<BubbleType> Type = new(BubbleType.Idle);
    [SerializeReference] public BlackboardVariable<float> LengthSeconds = new(2.0f);
    // Each line of the text becomes its own bubble, with the same type, speaker and length.
    [SerializeReference] public BlackboardVariable<bool> BubblePerLine = new(false);

    private ConversationInteractionModifier m_Interaction;

    public void SetConversationInteraction(ConversationInteractionModifier interaction) => m_Interaction = interaction;
    public ConversationInteractionModifier GetConversationInteraction() => m_Interaction;

    protected override Status OnStart()
    {
        if (m_Interaction == null)
        {
            LogFailure("Say must be under a Conversation Interaction.", isError: true);
            return Status.Failure;
        }

        Role speaker = State != null ? State.data.characterRole : Role.Default;
        string text = Line.Value ?? string.Empty;
        foreach (string bubble in BubblePerLine.Value ? text.Split('\n') : new[] { text })
        {
            speaker = State != null ? State.data.characterRole : Role.Default,
            text = Line.Value,
            type = BubbleType.Basic,
            seconds = LengthSeconds.Value,
        });
        return Status.Success;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

