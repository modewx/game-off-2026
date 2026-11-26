using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerAnimationState : MonoBehaviour
{
    [SerializeField] float walkingSpeed = 0.1f;

    private CharacterController controller;
    private CharacterMovement movement;
    private EffectApplier effects;
    private InternalState state;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<CharacterMovement>();
        effects = GetComponent<EffectApplier>();
        state = GetComponentInChildren<InternalState>(true);
    }

    void Update()
    {
        if (state == null) return;
        Vector3 velocity = controller.velocity;
        velocity.y = 0f;
        bool moving = velocity.sqrMagnitude > walkingSpeed * walkingSpeed;
        bool running = moving && movement != null && movement.running;
        state.data.navigationState = running ? NavigationState.Running : moving ? NavigationState.Walking : NavigationState.Idle;
        state.data.burning = effects != null && effects.Strength(EffectType.Fire) > 0f;
    }
}
