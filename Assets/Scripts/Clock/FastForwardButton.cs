using UnityEngine;

public class FastForwardButton : MonoBehaviour
{
    [SerializeField] RectTransform key;
    [SerializeField] RectTransform face;
    [SerializeField] float pressDepth = 12f;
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
