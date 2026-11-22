using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;

[BlackboardEnum]
public enum BubbleType
{
    Basic,
    Journal,
    Song,
    Devil,
    CanReply
}

// besides Space, what skips a Devil line while it's showing.
public enum SkipAction
{
    DefaultSkip,   // only Space
    AbsorbBubble,  // Q too, skip step's song and journal bubbles
    OpenInventory, // E too
    OnSelectSong, // Seleciona cancion
}

[Serializable]
public struct ConversationLine
{
    public Role speaker;
    [TextArea(2, 5)] public string text;
    public BubbleType type;
    public Song song;
    public float seconds;
    [Tooltip("Lines next to each other with the same step show together. A line added with + gets the next step.")]
    public int step;
    [Tooltip("Seconds after its step starts before this line appears, for a speaker's first line in the step; its later lines in the step follow in turn. In a step with a Devil line, Space shows it straight away.")]
    public float delaySeconds;
    [Tooltip("Devil lines only, for now: besides Space, the action that skips this line, e.g. Absorb Bubble on a line telling the player to press Q. In a step with a Devil line, Q and E only work when its showing Devil line asks for them.")]
    public SkipAction skippableWithAction;
    // From Whens around the Say that added it, with Default already turned into that NPC's role. Null: always shown.
    [NonSerialized] public List<StateCondition> conditions;

    public bool Applies => conditions == null || NpcWorld.Instance.Holds(Role.Default, conditions);
}

[CreateAssetMenu(menuName = "Game/Conversation")]
public class Conversation : ScriptableObject
{
    public string id = "";
    public Role speaker = Role.Default;
    public float secondsSpeaking = 2.5f;
    public List<ConversationLine> lines = new();
    public string missedStoryline = "";  // set on every speaker if they don't all arrive before the entry's hours end; empty: "Missed_<id>"

    [NonSerialized] private int m_LineCount = -1;

    // + copies the last line, step included, so lines added at the end get the next step instead.
    private void OnValidate()
    {
        if (m_LineCount >= 0)
        {
            for (int i = Mathf.Max(m_LineCount, 1); i < lines.Count; i++)
            {
                ConversationLine line = lines[i];
                line.step = lines[i - 1].step + 1;
                lines[i] = line;
            }
        }
        m_LineCount = lines.Count;
    }
}



[CreateAssetMenu(menuName = "Game/MultiNpcConversation")]
public class MultiNpcConversation : ScriptableObject
{
    public List<Conversation> multiLines = new();
}