using UnityEngine;

[CreateAssetMenu(menuName = "Characters/State Animation")]
public class StateAnimation : ScriptableObject
{
    public StatePattern when;
    public string trigger = "Idle";
    public float speed = 1f;
    public float intervalSeconds;
}
