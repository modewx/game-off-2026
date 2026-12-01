using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// hold to speed time up: the time scale starts at initialVelocity and builds up to maxVelocity, back to 1 on release.
// on Main Character, next to its PlayerInput and Rewind; NpcWorld adds it when the scene has none
public class Forward : MonoBehaviour
{
    [Tooltip("Time scale the moment it's pressed.")]
    [SerializeField] float initialVelocity = 2f;
    [Tooltip("Time scale gained per second held.")]
    [SerializeField] float acceleration = 2f;
    [Tooltip("Time scale it builds up to.")]
    [SerializeField, FormerlySerializedAs("fastScale")] float maxVelocity = 4f;

    private InputAction m_Action;
    private bool m_Held;
    private float m_HeldSince; // unscaled, so the ramp isn't sped up by itself

    // read each frame: a release message is lost when PlayerInput switches device mid-hold
    void Start() => m_Action = TryGetComponent(out PlayerInput input) && input.actions != null ? input.actions.FindAction("FastForward") : null;

    void Update()
    {
        bool held = m_Action != null && m_Action.IsPressed() && CharacterTime.World == TimeState.Running;
        if (held && !m_Held) m_HeldSince = Time.unscaledTime;
        // only while held and on the release, so it never fights another time scale
        if (held || m_Held) AdvancingClock.Instance.SetTimeScale(held ? Velocity(Time.unscaledTime - m_HeldSince) : 1f);
        m_Held = held;
    }

    private float Velocity(float heldSeconds) => Mathf.Min(maxVelocity, initialVelocity + acceleration * heldSeconds);

    // a disabled or destroyed component mid-hold doesn't leave the world fast
    void OnDisable()
    {
        if (m_Held && AdvancingClock.Instance != null) AdvancingClock.Instance.SetTimeScale(1f);
        m_Held = false;
    }
}
