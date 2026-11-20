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