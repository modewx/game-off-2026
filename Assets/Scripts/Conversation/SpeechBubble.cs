using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Febucci.TextAnimatorForUnity.TextMeshPro;
using Febucci.TextAnimatorForUnity;

[DefaultExecutionOrder(100)]
public class SpeechBubble : MonoBehaviour
{
    private static readonly List<SpeechBubble> visible = new();
    private static int laidOutFrame = -1;
    private static int created;

    // Statics survive between plays when the editor skips domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        visible.Clear();
        laidOutFrame = -1;
    }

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
    [Header("Size")]
    [Tooltip("Longer text wraps here and the bubble grows taller.")]
    [SerializeField] float maxTextWidth = 270f;
    [SerializeField] float minTextWidth = 60f;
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
    private Transform speaker;
    private Vector2 padding;
    private int id;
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

    // From now on, every frame, the bubble sits above this speaker, moved up if it would cover another bubble.
    public void PlaceAbove(Transform speaker)
    {
        this.speaker = speaker;
        var head = HeadOf(speaker);
        transform.position = head;
        transform.position += head - Bottom;
    }

    void OnEnable() => visible.Add(this);
    void OnDisable() => visible.Remove(this);

    void LateUpdate()
    {
        if (laidOutFrame == Time.frameCount) return;
        laidOutFrame = Time.frameCount;
        LayoutAll();
    }

    // Lower bubbles on screen keep their place above their speaker's head; the rest move up until they stop
    // overlapping, and any bubble past the edge of the screen is pushed back in. Rows of 40 pixels and then a
    // fixed order keep bubbles at about the same height from swapping places every frame.
    private static void LayoutAll()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var up = cam.transform.up;
        var order = new List<(SpeechBubble bubble, Vector3 screen)>();
        foreach (var bubble in visible)
        {
            if (bubble.speaker == null) continue;
            bubble.PlaceAbove(bubble.speaker);
            order.Add((bubble, cam.WorldToScreenPoint(bubble.Bottom)));
        }
        order.Sort((a, b) =>
        {
            int rows = Mathf.FloorToInt(a.screen.y / 40f).CompareTo(Mathf.FloorToInt(b.screen.y / 40f));
            return rows != 0 ? rows : a.bubble.id.CompareTo(b.bubble.id);
        });

        var placed = new List<Rect>();
        foreach (var (bubble, screen) in order)
        {
            var rect = bubble.ScreenRect(cam);
            if (screen.z <= 0f || rect.height <= 0f) continue;
            float perPixel = bubble.WorldHeight / rect.height;
            for (int tries = 0; tries < 8; tries++)
            {
                int hit = placed.FindIndex(r => r.Overlaps(rect));
                if (hit < 0) break;
                bubble.transform.position += up * ((placed[hit].yMax - rect.yMin + 4f) * perPixel);
                rect = bubble.ScreenRect(cam);
            }
            float dx = Mathf.Max(0f, -rect.xMin) - Mathf.Max(0f, rect.xMax - Screen.width);
            float dy = Mathf.Max(0f, -rect.yMin) - Mathf.Max(0f, rect.yMax - Screen.height);
            bubble.transform.position += (cam.transform.right * dx + up * dy) * perPixel;
            placed.Add(bubble.ScreenRect(cam));
        }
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
        id = created++;
        baseSprite = background.sprite;
        baseScale = transform.localScale;
        backgroundPosition = background.rectTransform.anchoredPosition;
        labelPosition = label.rectTransform.anchoredPosition;
        padding = -label.rectTransform.sizeDelta;
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax;
    }

    public void Show(ConversationLine line)
    {
        FitTo(line.text);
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

    // The label stretches with the root, and the background is sized to match it.
    private void FitTo(string text)
    {
        var size = label.GetPreferredValues(Regex.Replace(text, "<[^>]*>", ""), maxTextWidth, 0f);
        var root = (RectTransform)transform;
        root.sizeDelta = new Vector2(Mathf.Clamp(size.x + 1f, minTextWidth, maxTextWidth), size.y) + padding;
        background.rectTransform.sizeDelta = root.sizeDelta;
    }

    public void Grow(float factor)
    {
        baseScale *= factor;
        transform.localScale = baseScale;
    }

    private void SetShiny(bool on)
    {
        shiny = on;
        background.sprite = on && shinySprite != null ? shinySprite : baseSprite;
        if (on && sparkles == null) CreateSparkles();
        if (sparkles != null)
            foreach (var sparkle in sparkles) sparkle.gameObject.SetActive(on);
        if (on)
        {
            var edge = background.rectTransform.rect.size * background.rectTransform.localScale.x * 0.5f;
            for (int i = 0; i < sparkleCount; i++)
            {
                float angle = i * Mathf.PI * 2f / sparkleCount;
                sparkleSpots[i] = backgroundPosition + new Vector2(Mathf.Cos(angle) * edge.x, Mathf.Sin(angle) * edge.y);
            }
            return;
        }
        transform.localScale = baseScale;
        background.rectTransform.anchoredPosition = backgroundPosition;
        label.rectTransform.anchoredPosition = labelPosition;
    }

    private void CreateSparkles()
    {
        sparkles = new Image[sparkleCount];
        sparkleSpots = new Vector2[sparkleCount];
        for (int i = 0; i < sparkleCount; i++)
        {
            var sparkle = new GameObject("Sparkle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            sparkle.transform.SetParent(transform, false);
            sparkle.sprite = sparkleSprite;
            sparkle.color = sparkleColor;
            sparkle.raycastTarget = false;
            sparkle.rectTransform.sizeDelta = Vector2.one * sparkleSize;
            sparkles[i] = sparkle;
        }
    }
}
