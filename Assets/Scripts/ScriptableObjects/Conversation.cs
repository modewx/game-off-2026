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
    Devil
}

[Serializable]
public struct ConversationLine
{
    public Role speaker;
    [TextArea(2, 5)] public string text;
    public BubbleType type;
    public Song song;
    public float seconds;
    public bool simultaneous;
}

[CreateAssetMenu(menuName = "Game/Conversation")]
public class Conversation : ScriptableObject
{
    public string id = "";
    public Role speaker = Role.Default;
    public float secondsSpeaking = 2.5f;
    public List<ConversationLine> lines = new();
    public float waitSeconds = 30f;      // lines by other speakers: how long to wait for them to arrive
    public string missedStoryline = "";  // set on every speaker if they don't all arrive; empty: "Missed_<id>"
}



[CreateAssetMenu(menuName = "Game/MultiNpcConversation")]
public class MultiNpcConversation : ScriptableObject
{
    public List<Conversation> multiLines = new();
}