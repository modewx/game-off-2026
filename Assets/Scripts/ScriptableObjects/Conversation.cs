using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;

[BlackboardEnum]
public enum BubbleType
{
    Idle,
    Journal,
    Song
}

[Serializable]
public struct ConversationLine
{
    public Role speaker;
    [TextArea] public string text;
    public BubbleType type;
    public Song song;
    public float seconds;
}

[CreateAssetMenu(menuName = "Game/Conversation")]
public class Conversation : ScriptableObject
{
    public List<ConversationLine> lines = new();
}