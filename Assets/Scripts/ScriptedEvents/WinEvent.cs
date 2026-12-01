using UnityEngine;
using UnityEngine.InputSystem;

// the player won: the world stops, the screen fades to black and the credits roll, then the start screen
[CreateAssetMenu(menuName = "Scripted Events/Win")]
public class WinEvent : ScriptedEvent
{
    [SerializeField] float fadeSeconds = 2f;
    [Tooltip("On: the world freezes and the player's controls go off as the fade starts, so nothing goes on behind it and it can't be rewound.")]
    [SerializeField] bool stopsPlay = true;
    [Tooltip("Rolled once the screen is black, made from this prefab when the scene has none. Empty: the screen stays black.")]
    [SerializeField] Credits credits;

    public override void OnStart(ScriptedEventRun run)
    {
        ScreenFade.To(1f, fadeSeconds);
        if (!stopsPlay) return;
        CharacterTime.SetState(TimeState.Frozen);
        // a conversation ending would set the world running again, but with no controls nothing moves the player
        if (Player.Runner != null && Player.Runner.TryGetComponent(out PlayerInput input)) input.DeactivateInput();
    }

    // ScreenFade moves the alpha itself, so this only waits for it
    public override EventStatus OnUpdate(ScriptedEventRun run) => run.elapsed >= fadeSeconds ? EventStatus.Success : EventStatus.Running;

    public override void OnEnd(ScriptedEventRun run)
    {
        if (credits == null) return;
        if (FindAnyObjectByType<Credits>() == null) Instantiate(credits); // its Awake makes it the one Roll uses
        Credits.Roll();
    }
}
