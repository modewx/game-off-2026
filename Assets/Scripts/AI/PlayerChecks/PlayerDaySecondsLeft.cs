using UnityEngine;

// seconds of play until the day is over; they stand still while time does (conversations, the Devil, menus)
[CreateAssetMenu(menuName = "Rules/Player Check/Day Seconds Left")]
public class PlayerDaySecondsLeft : PlayerCheck
{
    public override float Measure(Transform target) => AdvancingClock.Instance != null ? AdvancingClock.Instance.SecondsLeft : 0f;
}
