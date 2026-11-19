using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say", story: "[Npc] Says [Line] as [Type] [Song] for [LengthSeconds]", category: "Action", id: "869b57fd082ed81e2e256244f06f52be")]
public partial class SayAction : StateAction, IUsesConversationInteraction
{
    [SerializeReference] public BlackboardVariable<string> Line;
    [SerializeReference] public BlackboardVariable<BubbleType> Type = new(BubbleType.Basic);
    // Only used with the Song type: absorbing the bubble gives the player this song. An empty Line shows its title.
    [SerializeReference] public BlackboardVariable<Song> Song;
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
        if (!AddLines(m_Interaction, speaker, Line.ValueOrDefault(), Type.ValueOrDefault(), Song.ValueOrDefault(), LengthSeconds.ValueOrDefault(), BubblePerLine.ValueOrDefault()))
            LogFailure("Say has the Song type but no Song, so the player can't absorb it.");
        return Status.Success;
    }

    // False when a Song line has no song; its bubble still shows.
    internal static bool AddLines(ConversationInteractionModifier interaction, Role speaker, string text, BubbleType type, Song song, float seconds, bool bubblePerLine)
    {
        if (type != BubbleType.Song) song = null;
        if (string.IsNullOrWhiteSpace(text) && song != null) text = !string.IsNullOrWhiteSpace(song.InventoryTitle) ? song.InventoryTitle : song.name;

        text ??= string.Empty;
        foreach (string bubble in bubblePerLine ? text.Split('\n') : new[] { text })
        {
            if (string.IsNullOrWhiteSpace(bubble)) continue;
            interaction.AddLine(new ConversationLine { speaker = speaker, text = bubble.Trim(), type = type, song = song, seconds = seconds });
        }
        return type != BubbleType.Song || song != null;
    }
}
