using UnityEngine;

public class AdvancingClock : MonoBehaviour
{
    public const int DayOver = -1;
    public static AdvancingClock Instance { get; private set; }

    [SerializeField] int startHour = 8;
    [SerializeField] float secondsPerHour = 30f;

    private float accumulatedTime;

    public int Hour
    {
        get
        {
            int hour = startHour + (int)(accumulatedTime / secondsPerHour);
            return hour < 24 ? hour : DayOver;
        }
    }

    void Awake() => Instance = this;

    void Update()
    {
        if (CharacterTime.World == TimeState.Running && Hour != DayOver) accumulatedTime += Time.deltaTime;
    }
}
