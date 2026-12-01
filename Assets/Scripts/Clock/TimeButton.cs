using UnityEngine;

public class TimeButton : MonoBehaviour
{
    [SerializeField] RectTransform key;
    [SerializeField] RectTransform face;
    [SerializeField] bool rewind;
    [SerializeField] float pressDepth = 12f;
    [SerializeField] float spinSpeed = 90f;

    private Vector2 keyUp;

    void Awake() => keyUp = key.anchoredPosition;

    void Update()
    {
        float speed = rewind ? Rewind.RewindSpeed : Time.timeScale > 1f ? Time.timeScale : 0f;
        key.anchoredPosition = speed > 0f ? keyUp + Vector2.down * pressDepth : keyUp;
        face.Rotate(0f, 0f, (rewind ? spinSpeed : -spinSpeed) * speed * Time.unscaledDeltaTime);
    }
}
