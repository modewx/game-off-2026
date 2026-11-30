using FMODUnity;
using UnityEngine;

// the FMOD Player Interactions events, in Resources so every scene finds them without setup
[CreateAssetMenu(menuName = "Audio/Player Sounds")]
public class PlayerSounds : ScriptableObject
{
    public EventReference convStart, convNextLine, absorbPerformance, absorbJournal;
    public EventReference coherenceLoss, finalCoherenceLoss;
    public EventReference pauseTime, unpauseTime, fastForward;

    private static PlayerSounds s_Get;

    public static PlayerSounds Get => s_Get != null ? s_Get : s_Get = Resources.Load<PlayerSounds>("Audio/PlayerSounds") ?? CreateInstance<PlayerSounds>();
}
