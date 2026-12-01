using FMOD.Studio;
using FMODUnity;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerFall : MonoBehaviour
{
    [SerializeField] float minFallDistance = 1.5f;
    [SerializeField] float stunSeconds = 1.2f;

    // the landing is in PlayerState on the history clock, so rewinding before a fall undoes it
    public float SecondsSinceFall => runner != null ? Rewind.Now - runner.state.landedAt : float.PositiveInfinity;
    public bool Stunned => SecondsSinceFall < stunSeconds; // from the clock, so right even the frame a rewind ends

    private CharacterController controller;
    private CharacterMovement movement;
    private InputMover input;
    private CharacterEffects effects;
    private ConversationRunner runner;
    private bool grounded;
    private bool airborne;
    private float highest;
    private bool stunned;
    private EventInstance fallSound; // the impact, then a loop held while stunned

    void Start()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<CharacterMovement>();
        input = GetComponent<InputMover>();
        effects = GetComponentInChildren<CharacterEffects>();
        runner = GetComponent<ConversationRunner>();
    }

    void Update()
    {
        // left alone while scrubbing: toggling controls would drop a key let go meanwhile, and a fall under way doesn't count
        if (CharacterTime.World == TimeState.Rewinding)
        {
            airborne = false;
            StopFallSound();
            return;
        }
        if (Stunned != stunned) Stun(Stunned);
        if (!Stunned) StopFallSound();

        bool nowGrounded = controller.isGrounded;
        float y = transform.position.y;
        if (!nowGrounded)
        {
            if (grounded)
            {
                airborne = true;
                highest = y;
            }
            else if (airborne) highest = Mathf.Max(highest, y);
        }
        else if (airborne)
        {
            airborne = false;
            if (highest - y >= minFallDistance) Land();
        }
        grounded = nowGrounded;
    }

    private void Land()
    {
        if (runner != null) runner.state.landedAt = Rewind.Now;
        Stun(true);
        if (effects != null) effects.Fall(stunSeconds);
        PlayFallSound();
    }

    void OnDisable() => StopFallSound();

    // only on a landing, so a rewind ending inside a stun doesn't fall again; not through Sfx, its loop is held here
    private void PlayFallSound()
    {
        StopFallSound();
        if (PlayerSounds.Get.highFall.IsNull) return;
        fallSound = RuntimeManager.CreateInstance(PlayerSounds.Get.highFall);
        RuntimeManager.AttachInstanceToGameObject(fallSound, gameObject);
        fallSound.start();
    }

    private void StopFallSound()
    {
        if (!fallSound.isValid()) return;
        fallSound.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        fallSound.release();
        fallSound.clearHandle();
    }

    // also when a rewind ends inside or outside a stun
    private void Stun(bool on)
    {
        stunned = on;
        if (on && movement != null)
        {
            movement.ApplyMoveDirection(Vector2.zero);
            movement.running = false;
        }
        if (input != null) input.EnableControls(!on, this);
    }
}
