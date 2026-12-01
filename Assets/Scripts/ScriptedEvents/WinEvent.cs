using UnityEngine;
using UnityEngine.InputSystem;

// the player won: the world stops and the screen fades out, staying covered after
[CreateAssetMenu(menuName = "Scripted Events/Win")]
public class WinEvent : ScriptedEvent
{
    [SerializeField] Color color = Color.black;
    [SerializeField] float fadeSeconds = 2f;
    [Tooltip("On: the world freezes and the player's controls go off as the fade starts, so nothing goes on behind it and it can't be rewound.")]
    [SerializeField] bool stopsPlay = true;

    public override void OnStart(ScriptedEventRun run)
    {
        ScreenFade.Set(color, 0f);
        if (!stopsPlay) return;
        CharacterTime.SetState(TimeState.Frozen);
        // a conversation ending would set the world running again, but with no controls nothing moves the player
        if (Player.Runner != null && Player.Runner.TryGetComponent(out PlayerInput input)) input.DeactivateInput();
    }

    public override EventStatus OnUpdate(ScriptedEventRun run)
    {
        // TODO(human): fade the screen from clear to covered over fadeSeconds, and say when it's done
        ScreenFade.Set(color, 1f);
        return EventStatus.Success;
    }
}
