using UnityEngine;

public class AdvancingClock : MonoBehaviour
{
    [SerializeField]
    int startHour = 8;

    [SerializeField]
    float secondsPerHour = 30f;

    private float accumulatedTime;

    public const int DayOver = -1;

    public int Hour
    {
        get
        {
            int hour = startHour + (int)(accumulatedTime / secondsPerHour);
            return hour < 24 ? hour : DayOver;
        }
    }

    public static AdvancingClock Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (Hour == DayOver) return;
        accumulatedTime += Time.deltaTime;
        Debug.Log(Hour);
    }
}