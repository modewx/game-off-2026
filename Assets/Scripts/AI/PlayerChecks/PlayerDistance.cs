using UnityEngine;

// Meters from the player to the target. With no target or no player, infinitely far.
[CreateAssetMenu(menuName = "Rules/Player Check/Distance")]
public class PlayerDistance : PlayerCheck
{
    public override float Measure(Transform target) =>
        target == null || Player.Transform == null ? float.PositiveInfinity : Vector3.Distance(Player.Transform.position, target.position);
}
