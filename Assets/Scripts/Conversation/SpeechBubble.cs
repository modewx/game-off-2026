using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpeechBubble : MonoBehaviour
{
    [SerializeField] Image background;
    [SerializeField] TMP_Text label;
    [SerializeField] Color basicColor = Color.white;
    [SerializeField] Color journalColor = new(0.55f, 0.75f, 1f);
    [SerializeField] Color songColor = new(1f, 0.5f, 0.5f);
    [SerializeField] Color devilColor = new(0.6f, 0.2f, 0.8f);

    public void Show(ConversationLine line)
    {
        label.text = line.text;
        background.color = line.type switch
        {
            BubbleType.Journal => journalColor,
            BubbleType.Song => songColor,
            BubbleType.Devil => devilColor,
            _ => basicColor
        };
    }
}