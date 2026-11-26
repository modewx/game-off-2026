using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerFall : MonoBehaviour
{
    [SerializeField] float minFallDistance = 1.5f;
    [SerializeField] float stunSeconds = 1.2f;

    public float SecondsSinceFall => Time.time - landedAt;

    private CharacterController controller;
    private CharacterMovement movement;
    private InputMover input;
    private CharacterEffects effects;
    private bool grounded;
    private bool airborne;
    private float highest;
    private float landedAt = float.NegativeInfinity;
    private float stunLeft;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<CharacterMovement>();
        input = GetComponent<InputMover>();
        effects = GetComponentInChildren<CharacterEffects>();
    }

    void Update()
    {
        if (stunLeft > 0f)
        {
            stunLeft -= Time.deltaTime;
            if (stunLeft <= 0f && input != null) input.EnableControls(true);
        }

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
        landedAt = Time.time;
        stunLeft = stunSeconds;
        if (movement != null)
        {
            movement.ApplyMoveDirection(Vector2.zero);
            movement.running = false;
        }
        if (input != null) input.EnableControls(false);
        if (effects != null) effects.Fall(stunSeconds);
    }
}
