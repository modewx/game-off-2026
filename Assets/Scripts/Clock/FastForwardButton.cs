using UnityEngine;

public class FastForwardButton : MonoBehaviour
{
    [SerializeField] RectTransform key;
    [SerializeField] RectTransform face;
    [Tooltip("How far the F key sinks while time goes fast, in sprite pixels.")]
    [SerializeField] float pressDepth = 12f;
    [Tooltip("Degrees per second the clock face turns at normal speed. It turns as fast as time goes, so faster as the fast forward builds up.")]
    [SerializeField] float spinSpeed = 90f;

    private Vector2 keyUp;

    void Awake() => keyUp = key.anchoredPosition;

    void Update()
    {
        bool fast = Time.timeScale > 1f;
        key.anchoredPosition = fast ? keyUp + Vector2.down * pressDepth : keyUp;
        if (fast) face.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
    }
}
