using UnityEngine;


public class GameClock : MonoBehaviour
{
    
    [SerializeField]
    int startHour = 8;

    
    [SerializeField]
    float secondsPerHour = 30f;

   
    private float accumulatedTime;


    public int Hour => startHour + (int)(accumulatedTime / secondsPerHour);

    //GameClock.Instance.Hour.
    public static GameClock Instance { get; private set; }


    void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        accumulatedTime += Time.deltaTime;


        Debug.Log(Hour);

    }
}
