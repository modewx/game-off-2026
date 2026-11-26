using UnityEngine;

// Seconds since the player last landed from a fall; infinitely long if it never fell.
[CreateAssetMenu(menuName = "Rules/Player Check/Fell")]
public class PlayerFell : PlayerCheck
{
    public override float Measure(Transform target) => Player.Fall != null ? Player.Fall.SecondsSinceFall : float.PositiveInfinity;
}
