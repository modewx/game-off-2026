using UnityEngine;

// Placeholder for the idle sprite animation: keeps moving while paused, stops only when frozen.
public class IdleBob : MonoBehaviour
{
    [SerializeField] float amount = 0.05f;
    [SerializeField] float speed = 3f;

    private CharacterTime time;
    private Vector3 baseScale;
    private float phase;

    void Start()
    {
        time = GetComponentInParent<CharacterTime>();
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (time != null && time.state == TimeState.Frozen) return;
        phase += Time.deltaTime * speed;
        transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + Mathf.Sin(phase) * amount), baseScale.z);
    }
}
