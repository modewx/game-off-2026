using System;
using System.Collections.Generic;
using UnityEngine;

public enum BubbleType
{
    Idle,
    Journal,
    Song
}

[Serializable]
public struct ConversationLine
{
    public string speaker;
    [TextArea] public string text;
    public BubbleType type;
    public float seconds;
}

[CreateAssetMenu(menuName = "Game/Conversation")]
public class Conversation : ScriptableObject
{
    public List<ConversationLine> lines = new();
}