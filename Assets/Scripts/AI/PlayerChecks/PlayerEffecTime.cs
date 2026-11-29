using UnityEngine;

// how long an effect has been running on the player
[CreateAssetMenu(menuName = "Rules/Player Check/EffectTime")]
public class PlayerEffectTime : PlayerCheck
{
    [SerializeField] EffectType effect = EffectType.Fire;

    public override float Measure(Transform target) => Player.Effects != null ? Player.Effects.TimeRunning(effect) : 0f;

    public override bool Rewinds => false; // effect timers aren't recorded
}
