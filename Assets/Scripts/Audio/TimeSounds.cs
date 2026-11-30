using FMOD.Studio;
using FMODUnity;
using UnityEngine;

// pause and fast forward sounds, read from the world's time each frame
public class TimeSounds : MonoBehaviour
{
    private bool frozen;
    private int epoch;
    private EventInstance fastForward;
    private bool pauseMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() => DontDestroyOnLoad(new GameObject(nameof(TimeSounds), typeof(TimeSounds)));

    void Update()
    {
        Pause();
        FastForward(Time.timeScale > 1f);
        PauseMenu(Player.Songs != null && Player.Songs.PauseMenuOpen);
    }

    void OnDestroy()
    {
        FastForward(false);
        PauseMenu(false);
    }

    // Pause Game starts a snapshot only Unpause Game stops, so they follow the menu being open, however it closes.
    // not through Sfx: a rewind must never replay the snapshot's start
    private void PauseMenu(bool open)
    {
        if (open == pauseMenu) return;
        pauseMenu = open;
        EventReference sound = open ? PlayerSounds.Get.pauseGame : PlayerSounds.Get.unpauseGame;
        if (!sound.IsNull) RuntimeManager.PlayOneShot(sound, At);
    }

    // the pause menu and devil lines freeze time; a rewind puts it back without anyone pausing, so it only catches up
    private void Pause()
    {
        if (CharacterTime.World == TimeState.Rewinding) return;
        bool now = CharacterTime.World == TimeState.Frozen;
        bool rewound = epoch != Rewind.Epoch;
        epoch = Rewind.Epoch;
        if (now != frozen && !rewound) Sfx.Play(now ? PlayerSounds.Get.pauseTime : PlayerSounds.Get.unpauseTime, At);
        frozen = now;
    }

    private void FastForward(bool on)
    {
        if (on == fastForward.isValid() || PlayerSounds.Get.fastForward.IsNull) return;
        if (on)
        {
            fastForward = RuntimeManager.CreateInstance(PlayerSounds.Get.fastForward);
            fastForward.start();
            return;
        }
        fastForward.setParameterByNameWithLabel("FastForward", "Off"); // plays the release tail
        fastForward.release();
        fastForward.clearHandle();
    }

    private static Vector3 At => Player.Transform != null ? Player.Transform.position : Vector3.zero;
}
