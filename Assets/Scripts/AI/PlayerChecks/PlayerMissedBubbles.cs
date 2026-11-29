using UnityEngine;

// How many bubbles the player saw and didn't take (or answer), still there to get while their NPC's schedule entry lasts.
[CreateAssetMenu(menuName = "Rules/Player Check/Missed Bubbles")]
public class PlayerMissedBubbles : PlayerCheck
{
    [Tooltip("Off: song and journal bubbles not taken. On: CanReply bubbles not answered.")]
    [SerializeField] bool replies;

    public override float Measure(Transform target) => Player.Runner != null ? Player.Runner.Missed(replies) : 0f;

    public override bool Rewinds => false; // what was taken stays taken
}
