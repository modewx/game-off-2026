using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Febucci.TextAnimatorForUnity.TextMeshPro;
using Febucci.TextAnimatorForUnity;

public class SpeechBubble : MonoBehaviour
{
    [SerializeField] Image background;
    [SerializeField] TMP_Text label;
    [SerializeField] TextAnimator_TMP textAnimator;
    [SerializeField] TypewriterComponent typewriter;
    [SerializeField] Color basicColor = Color.white;
    [SerializeField] Color journalColor = new(0.55f, 0.75f, 1f);
    [SerializeField] Color songColor = new(1f, 0.5f, 0.5f);
    [SerializeField] Color devilColor = new(0.6f, 0.2f, 0.8f);
    [Header("Placement")]
    [Tooltip("Space between the speaker's head and the bubble.")]
    [SerializeField] float headGap = 0.15f;
    [Tooltip("Only for speakers with no renderer to find the head of.")]
    [SerializeField] Vector3 fallbackOffset = new(0f, 2f, 0f);
    [Header("Shiny (CanReply)")]
    [Tooltip("Empty: the normal bubble sprite, tinted with Shiny Color.")]
    [SerializeField] UnityEngine.Sprite shinySprite;
    [Tooltip("Empty: a plain diamond.")]
    [SerializeField] UnityEngine.Sprite sparkleSprite;
    [SerializeField] Color shinyColor = new(1f, 0.8f, 0.2f);
    [SerializeField] Color sparkleColor = new(1f, 0.97f, 0.75f);
    [SerializeField] int sparkleCount = 8;
    [SerializeField] float sparkleSize = 18f;
    [SerializeField] float bobHeight = 6f;
    [SerializeField] float pulse = 0.04f;

    private UnityEngine.Sprite baseSprite;
    private Vector3 baseScale;
    private Vector2 backgroundPosition;
    private Vector2 labelPosition;
    private Image[] sparkles;
    private Vector2[] sparkleSpots;
    private bool shiny;
    private readonly Vector3[] corners = new Vector3[4];

    public float WorldHeight
    {
        get
        {
            background.rectTransform.GetWorldCorners(corners);
            return Vector3.Distance(corners[0], corners[1]);
        }
    }

    public Vector3 Top
    {
        get
        {
            background.rectTransform.GetWorldCorners(corners);
            return (corners[1] + corners[2]) / 2f;
        }
    }

    public Vector3 Bottom
    {
        get
        {
            background.rectTransform.GetWorldCorners(corners);
            return (corners[0] + corners[3]) / 2f;
        }
    }

    // Just above the speaker's head, found from its renderers.
    public Vector3 HeadOf(Transform speaker)
    {
        float top = float.NegativeInfinity;
        foreach (var part in speaker.GetComponentsInChildren<Renderer>())
            if (part is not ParticleSystemRenderer && !part.TryGetComponent<TMP_Text>(out _)) top = Mathf.Max(top, part.bounds.max.y);
        if (float.IsNegativeInfinity(top)) return speaker.position + fallbackOffset;
        return new Vector3(speaker.position.x, top + headGap, speaker.position.z);
    }

    public void PlaceAbove(Transform speaker)
    {
        var head = HeadOf(speaker);
        transform.position = head;
        transform.position += head - Bottom;
    }

    public Rect ScreenRect(Camera cam)
    {
        background.rectTransform.GetWorldCorners(corners);
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (var corner in corners)
        {
            Vector2 point = cam.WorldToScreenPoint(corner);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    void Awake()
    {
        baseSprite = background.sprite;
        baseScale = transform.localScale;
        backgroundPosition = background.rectTransform.anchoredPosition;
        labelPosition = label.rectTransform.anchoredPosition;
    }

    public void Show(ConversationLine line)
    {
        typewriter.ShowText(line.text);

        background.color = line.type switch
        {
            BubbleType.Journal => journalColor,
            BubbleType.Song => songColor,
            BubbleType.Devil => devilColor,
            BubbleType.CanReply => shinyColor,
            _ => basicColor
        };
        SetShiny(line.type == BubbleType.CanReply);
    }

    void Update()
    {
        if (!shiny) return;
        float t = Time.unscaledTime;
        var bob = new Vector2(0f, bobHeight * Mathf.Sin(t * 3f));
        transform.localScale = baseScale * (1f + pulse * Mathf.Sin(t * 4f));
        background.rectTransform.anchoredPosition = backgroundPosition + bob;
        label.rectTransform.anchoredPosition = labelPosition + bob;
        for (int i = 0; i < sparkles.Length; i++)
        {
            var rect = sparkles[i].rectTransform;
            rect.anchoredPosition = sparkleSpots[i] + bob;
            rect.localScale = Vector3.one * Mathf.Abs(Mathf.Sin(t * 3f + i * 1.7f));
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f + t * 90f);
        }
    }

    private void SetShiny(bool on)
    {
        shiny = on;
        background.sprite = on && shinySprite != null ? shinySprite : baseSprite;
        if (on && sparkles == null) CreateSparkles();
        if (sparkles != null)
            foreach (var sparkle in sparkles) sparkle.gameObject.SetActive(on);
        if (on) return;
        transform.localScale = baseScale;
        background.rectTransform.anchoredPosition = backgroundPosition;
        label.rectTransform.anchoredPosition = labelPosition;
    }

    private void CreateSparkles()
    {
        sparkles = new Image[sparkleCount];
        sparkleSpots = new Vector2[sparkleCount];
        var edge = background.rectTransform.rect.size * background.rectTransform.localScale.x * 0.5f;
        for (int i = 0; i < sparkleCount; i++)
        {
            var sparkle = new GameObject("Sparkle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            sparkle.transform.SetParent(transform, false);
            sparkle.sprite = sparkleSprite;
            sparkle.color = sparkleColor;
            sparkle.raycastTarget = false;
            sparkle.rectTransform.sizeDelta = Vector2.one * sparkleSize;
            float angle = i * Mathf.PI * 2f / sparkleCount;
            sparkleSpots[i] = backgroundPosition + new Vector2(Mathf.Cos(angle) * edge.x, Mathf.Sin(angle) * edge.y);
            sparkles[i] = sparkle;
        }
    }
}
