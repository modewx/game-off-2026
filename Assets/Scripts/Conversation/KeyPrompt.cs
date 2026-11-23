using TMPro;
using UnityEngine;

public class KeyPrompt : MonoBehaviour
{
    // Without a prefab, the key shows as plain text.
    public static KeyPrompt Create(KeyPrompt prefab, string key, float size, Color color)
    {
        if (prefab != null)
        {
            var made = Instantiate(prefab);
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
        prompt.gameObject.SetActive(false);
        return prompt;
    }

    public void Show(Vector3 position)
    {
        transform.position = position;
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    void LateUpdate() => transform.rotation = Camera.main.transform.rotation;
}
