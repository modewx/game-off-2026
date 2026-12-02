using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say", story: "[Npc] Says [Line] as [Type] [Song] for [LengthSeconds]", category: "Action", id: "869b57fd082ed81e2e256244f06f52be")]
public partial class SayAction : StateAction, IUsesConversationInteraction
{
    // End a bubble's text with |seconds (e.g. "Hello there|1.5") to give it its own length instead of Length Seconds.
    [SerializeReference] public BlackboardVariable<string> Line;
    [SerializeReference] public BlackboardVariable<BubbleType> Type = new(BubbleType.Basic);
    // Only used with the Song type: absorbing the bubble gives the player this song. An empty Line shows its title.
    [SerializeReference] public BlackboardVariable<Song> Song;
    // Only used with the Journal type: what the journal shows once absorbed. Empty: the line.
    [SerializeReference] public BlackboardVariable<string> AbsorbedJournalTitle;
    [SerializeReference] public BlackboardVariable<float> LengthSeconds = new(5.0f);
    // Each line of the text becomes its own bubble, with the same type, speaker and length.
    [SerializeReference] public BlackboardVariable<bool> BubblePerLine = new(false);
    [SerializeReference] public BlackboardVariable<bool> SimultaneousWithPrevious = new(false);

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
        if (!AddLines(this, m_Interaction, speaker, Line.ValueOrDefault(), Type.ValueOrDefault(), Song.ValueOrDefault(), AbsorbedJournalTitle.ValueOrDefault(), LengthSeconds.ValueOrDefault(),
                BubblePerLine.ValueOrDefault(), SimultaneousWithPrevious.ValueOrDefault(), LineConditions(this, m_Interaction, speaker)))
            LogFailure("Say has the Song type but no Song, so the player can't absorb it.");
        return Status.Success;
    }

    // Whens between a Say and its Conversation Interaction make its lines optional: they show only while the Whens hold.
    internal static List<StateCondition> LineConditions(Node say, ConversationInteractionModifier interaction, Role owner)
    {
        List<StateCondition> conditions = NodeContext.WhensBetween(say, interaction).ConvertAll(w =>
        {
            StateCondition c = w.Condition;
            if (c.who == Role.Default) c.who = owner; // checked later by the conversation, not by this NPC's graph
            return c;
        });
        return conditions.Count > 0 ? conditions : null;
    }

    // False when a Song line has no song; its bubble still shows.
    internal static bool AddLines(Node from, ConversationInteractionModifier interaction, Role speaker, string text, BubbleType type, Song song, string journalTitle,
        float seconds, bool bubblePerLine, bool withPrevious, List<StateCondition> conditions)
    {
        if (type != BubbleType.Song) song = null;
        if (type != BubbleType.Journal) journalTitle = null;
        string title = song == null ? null : !string.IsNullOrWhiteSpace(song.InventoryTitle) ? song.InventoryTitle : song.name;
        if (string.IsNullOrWhiteSpace(text) && song != null) text = title;

        text ??= string.Empty;
        foreach (string bubble in bubblePerLine ? text.Split('\n') : new[] { text })
        {
            if (string.IsNullOrWhiteSpace(bubble)) continue;
            (string said, float own) = LineTiming.Parse(bubble.Trim(), seconds);
            if (said.Length == 0 && song != null) said = title; // "|3" on a Song line still shows its title
            interaction.AddLine(new ConversationLine { speaker = speaker, text = said, type = type, song = song, absorbedJournalTitle = journalTitle, seconds = own, conditions = conditions }, from, withPrevious);
            withPrevious = false; // only the first bubble
        }
        return type != BubbleType.Song || song != null;
    }
}
