using UnityEngine;
using UnityEngine.UIElements;

[ExecuteAlways]
public class AdvancingClock : MonoBehaviour
{
    public const int DayOver = -1;
    public static AdvancingClock Instance { get; private set; }

    [SerializeField] int startHour = 8;
    [SerializeField] int endHour = 24;
    [SerializeField] float secondsPerHour = 30f;
    [Tooltip("0 = Start Hour, 1 = End Hour. Drag it to move the clock, in the editor or while playing.")]
    [SerializeField, Range(0f, 1f)] float timeOfDay;


    private float accumulatedTime;
    private bool started;

    public int Hour
    {
        get
        {
            int hour = startHour + (int)(accumulatedTime / secondsPerHour);
            return hour < endHour ? hour : DayOver;
        }
    }

    public int StartHour => startHour;
    public int EndHour => endHour;
    public float DayProgress => Mathf.Clamp01(accumulatedTime / DayLength);
    public float SecondsLeft => Mathf.Max(0f, DayLength - accumulatedTime);
    private float DayLength => secondsPerHour * (endHour - startHour);

    public float Seconds
    {
        get => accumulatedTime;
        set => accumulatedTime = value;
    }

    void OnEnable()
    {
        Instance = this;
        if (!Application.isPlaying) accumulatedTime = timeOfDay * DayLength;
    }

    void Start() => started = true;

    void Update()
    {
        if (!Application.isPlaying) return;
        // keeps counting past the day's end (Hour stays Day Over), so chatter timers on it go on
        if (CharacterTime.World == TimeState.Running) accumulatedTime += Time.deltaTime;
        timeOfDay = DayProgress;
    }

    void OnValidate()
    {
        if (Application.isPlaying && !started) return;
        accumulatedTime = timeOfDay * DayLength;
#if UNITY_EDITOR
        if (!Application.isPlaying) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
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
