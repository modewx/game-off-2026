using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpeechBubble : MonoBehaviour
{
    [SerializeField] Image background;
    [SerializeField] TMP_Text label;
    [SerializeField] Color idleColor = Color.white;
    [SerializeField] Color journalColor = new(0.55f, 0.75f, 1f);
    [SerializeField] Color songColor = new(1f, 0.5f, 0.5f);

    public void Show(ConversationLine line)
    {
        label.text = line.text;
        background.color = line.type switch
        {
            BubbleType.Journal => journalColor,
            BubbleType.Song => songColor,
            _ => idleColor
        };
    }
}