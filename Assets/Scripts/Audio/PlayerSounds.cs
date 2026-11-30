using FMODUnity;
using UnityEngine;

// the FMOD Player Interactions and UI events, in Resources so every scene finds them without setup
[CreateAssetMenu(menuName = "Audio/Player Sounds")]
public class PlayerSounds : ScriptableObject
{
    public EventReference convStart, convNextLine, absorbPerformance, absorbJournal;
    public EventReference coherenceLoss, finalCoherenceLoss;
    public EventReference pauseTime, unpauseTime, fastForward;
    [Header("UI")]
    public EventReference openPerfMenu, closePerfMenu, selectPerf;
    [Tooltip("Pause Game starts the Pause Game snapshot and only Unpause Game stops it, so they're held from the pause menu's state.")]
    public EventReference pauseGame, unpauseGame;

    private static PlayerSounds s_Get;

    public static PlayerSounds Get => s_Get != null ? s_Get : s_Get = Resources.Load<PlayerSounds>("Audio/PlayerSounds") ?? CreateInstance<PlayerSounds>();
}
