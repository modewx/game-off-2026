using UnityEngine;

// How much of an effect the player is under, e.g. Fire: the seconds it lasts now, which grow while the player stays in it.
// 0 when the player isn't under it.
[CreateAssetMenu(menuName = "Rules/Player Check/Effect")]
public class PlayerEffect : PlayerCheck
{
    [SerializeField] EffectType effect = EffectType.Fire;

    public override float Measure(Transform target) => Player.Effects != null ? Player.Effects.Strength(effect) : 0f;

    public override bool Rewinds => false; // effect timers aren't recorded
}
