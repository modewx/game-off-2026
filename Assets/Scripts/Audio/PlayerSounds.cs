using FMODUnity;
using UnityEngine;

// the FMOD Player Interactions, UI, music and snapshots, in Resources so every scene finds them without setup
[CreateAssetMenu(menuName = "Audio/Player Sounds")]
public class PlayerSounds : ScriptableObject
{
    public EventReference convStart, convNextLine, absorbPerformance, absorbJournal;
    public EventReference coherenceLoss, finalCoherenceLoss;
    public EventReference pauseTime, unpauseTime, fastForward;
    [Tooltip("The jester landing a fall: the impact, then its loop while stunned.")]
    public EventReference highFall;
    [Header("UI")]
    public EventReference openPerfMenu, closePerfMenu, selectPerf;
    [Tooltip("Played as the pause menu opens and closes. The Pause Snapshot is held from code, so their own snapshot commands aren't needed.")]
    public EventReference pauseGame, unpauseGame;
    [Header("Music and snapshots")]
    [Tooltip("Loops from the first scene on, under everything. Its reverse, a copy of it on the reversed audio, plays while rewinding.")]
    public Theme mainTheme;
    [Tooltip("Plays instead of the main theme while the intro is on. Empty: the main theme plays.")]
    public Theme introTheme;
    [Tooltip("Held while time is frozen: the pause menu and Devil lines.")]
    public EventReference pauseSnapshot;
    [Tooltip("Held while fast forwarding.")]
    public EventReference fastForwardSnapshot;

    private static PlayerSounds s_Get;

    public static PlayerSounds Get => s_Get != null ? s_Get : s_Get = Resources.Load<PlayerSounds>("Audio/PlayerSounds") ?? CreateInstance<PlayerSounds>();

    // music whose pitch follows the global Speed: forward on 1..2, reverse on -1..-2. the reverse is the forward's loop
    // backwards, so spots mirror around its length; the forward can run longer, with the tail its loop crossfades with
    [System.Serializable]
    public struct Theme
    {
        public EventReference forward, reverse;
    }
}
