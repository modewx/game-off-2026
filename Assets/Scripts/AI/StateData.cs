public enum EmotionalState
{
    Neutral,
    Happy,
    Sad,
    Angry,
}

public enum Role
{
    Default = 0,
    King = 1,
    Queen = 2,
    Inquisitor = 3,
    RedBaron = 4,
    Chancellor = 5,
    Knight = 6,
    Princess = 7,
    Priest = 8,
    Treasurer = 9,
    Duchess = 10,
    Commander = 11,
    Devil = 12
}

public enum NavigationState
{
    Idle,
    Walking,
    Talking
}

public class InternalStateData
{
    public EmotionalState variableDeFelicidad;
    public NavigationState navigationState;
    public Role role;
    public bool possessed = false;
    public float TimerTargetSeconds = 0.0f;

    public bool shifgrethorBroken = false;
    private float timerAccumulationSeconds;

    //private  
    public void AdvanceTimer(float deltaTime)
    {
        timerAccumulationSeconds += deltaTime;
    }

    public void ResetCurrentTimer()
    {
        timerAccumulationSeconds = 0.0f;
    }
    public float GetCurrentTimer()
    {
        return timerAccumulationSeconds;
    }
} 