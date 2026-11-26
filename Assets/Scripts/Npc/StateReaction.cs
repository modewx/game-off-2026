using UnityEngine;

public enum ReactionIcon
{
    None,
    Heart,
    Tear,
    Anger,
}

public enum ReactionMotion
{
    None,
    Hop,
    Droop,
    Shake,
}

[CreateAssetMenu(menuName = "Characters/State Reaction")]
public class StateReaction : ScriptableObject
{
    public StatePattern when;
    public ReactionIcon icon;
    public Color color = Color.white;
    public ReactionMotion motion;
    public float seconds = 1.2f;
    public float intervalSeconds = 5f;
}
