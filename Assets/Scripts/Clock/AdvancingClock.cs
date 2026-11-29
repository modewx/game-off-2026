using UnityEngine;
using UnityEngine.UIElements;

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

    public float Seconds
    {
        get => accumulatedTime;
        set => accumulatedTime = value;
    }

    void Awake() => Instance = this;

    void Update()
    {
        if (CharacterTime.World == TimeState.Running && Hour != DayOver) accumulatedTime += Time.deltaTime;
    }

    public void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
    }

    public void ResetHour()
    {
        accumulatedTime = 0.0f;

    }
}
