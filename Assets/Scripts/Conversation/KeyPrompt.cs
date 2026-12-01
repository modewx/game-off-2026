using TMPro;
using UnityEngine;

[DefaultExecutionOrder(200)]
public class KeyPrompt : MonoBehaviour
{
    private SpeechBubble above;
    private float gap;

    // Without a prefab, the key shows as plain text.
    public static KeyPrompt Create(KeyPrompt prefab, string key, float size, Color color)
    {
        if (prefab != null)
        {
            var made = Instantiate(prefab);
            DrawOnTop.Apply(made.gameObject);
            made.gameObject.SetActive(false);
            return made;
        }

        var prompt = new GameObject($"{key} Prompt").AddComponent<KeyPrompt>();
        var label = prompt.gameObject.AddComponent<TextMeshPro>();
        label.text = key;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.alignment = TextAlignmentOptions.Bottom;
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        DrawOnTop.Apply(prompt.gameObject);
        prompt.gameObject.SetActive(false);
        return prompt;
    }

    public void Show(Vector3 position)
    {
        above = null;
        transform.position = position;
        gameObject.SetActive(true);
    }

    // Follows the bubble after the bubbles are laid out for the frame.
    public void ShowAbove(SpeechBubble bubble, float gap)
    {
        above = bubble;
        this.gap = gap;
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    void LateUpdate()
    {
        var cam = Camera.main.transform;
        if (above != null) transform.position = above.Top + cam.up * gap;
        transform.rotation = cam.rotation;
    }
}
