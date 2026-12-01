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

    // statics survive between plays when domain reload is off
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        visible.Clear();
        laidOutFrame = -1;
    }

    [System.Serializable]
    private struct TypeArt
    {
        public BubbleType type;
        public UnityEngine.Sprite box, namePlate;
        public Color textColor;
        public GameObject icon;
    }

    [SerializeField] Image background;
    [SerializeField] TMP_Text label;
    [SerializeField] TextAnimator_TMP textAnimator;
    [SerializeField] TypewriterComponent typewriter;
    [SerializeField] Color basicColor = Color.white;
    [SerializeField] Color journalColor = new(0.55f, 0.75f, 1f);
    [SerializeField] Color songColor = new(1f, 0.5f, 0.5f);
    [SerializeField] Color devilColor = new(0.6f, 0.2f, 0.8f);
    [SerializeField] bool tintByType = true;
    [Tooltip("For bubbles that show their letters by age instead of typing them (idle chatter), so a rewind can take them away.")]
    [SerializeField] float lettersPerSecond = 40f;
    [Header("Speaker")]
    [SerializeField] TMP_Text speakerName;
    [SerializeField] Image namePlate;
    [SerializeField] Image portrait;
    [SerializeField, Range(0.1f, 1f)] float portraitCrop = 0.55f;
    [SerializeField] TypeArt[] typeArt = { };
    [Header("Placement")]
    [Tooltip("Space between the speaker's head and the bubble.")]
    [SerializeField] float headGap = 0.45f;
    [Tooltip("From the bubble's right edge to the tip of its tail, which points at the speaker.")]
    [SerializeField] float tailInset = 42f;
    [Tooltip("Only for speakers with no renderer to find the head of.")]
    [SerializeField] Vector3 fallbackOffset = new(0f, 2f, 0f);
    [Header("Size")]
    [Tooltip("Longer text wraps here and the bubble grows taller.")]
    [SerializeField] float maxTextWidth = 270f;
    [SerializeField] float minTextWidth = 60f;
    [Tooltip("Short lines still get a bubble this tall.")]
    [SerializeField] float minHeight = 80f;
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
    [Header("Timer")]
    [Tooltip("Bar on top of the bubble that fills while the line lasts.")]
    [SerializeField] float timerHeight = 6f;
    [SerializeField] float timerGap = 4f;
    [SerializeField] Color timerTrackColor = new(0f, 0f, 0f, 0.35f);
    [SerializeField] Color timerColor = Color.white;
    [SerializeField] Color shinyTimerColor = new(1f, 0.8f, 0.2f);

    private UnityEngine.Sprite baseSprite;
    private UnityEngine.Sprite baseNamePlate;
    private Color baseTextColor;
    private Vector3 baseScale;
    private Vector2 backgroundPosition;
    private Vector2 labelPosition;
    private Image[] sparkles;
    private Vector2[] sparkleSpots;
    private bool shiny;
    private Image timerTrack;
    private Image timerFill;
    private CanvasGroup group; // only once something fades the bubble
    private Transform speaker;
    private Vector3 headOffset;
    private bool measured;
    private Vector2 padding;
    private int id;
    private int shownLetters;
    private readonly Vector3[] corners = new Vector3[4];

    public UnityEngine.Sprite BackgroundSprite => background.sprite;
    public TMP_FontAsset Font => label.font;
    public Color TextColor => label.color;
    public Color BasicColor => basicColor;
    public Color JournalColor => journalColor;
    public Color DevilColor => devilColor;
    public Color ShinyColor => shinyColor;
    public Color SparkleColor => sparkleColor;

    public (UnityEngine.Sprite box, UnityEngine.Sprite pattern, UnityEngine.Sprite namePlate, Color text) ArtOf(BubbleType type)
    {
        int found = System.Array.FindIndex(typeArt, art => art.type == type);
        if (found < 0) return (background.sprite, null, null, label.color);
        TypeArt chosen = typeArt[found];
        return (chosen.box, chosen.icon != null ? chosen.icon.GetComponent<Image>().sprite : null, chosen.namePlate, chosen.textColor);
    }

    // bottom of the bubble to the top of its timer bar, if it shows
    public float WorldHeight => Vector3.Distance(Bottom, Top);

    public Vector3 Top
    {
        get
        {
            (TimerShowing ? timerTrack.rectTransform : background.rectTransform).GetWorldCorners(corners);
            return (corners[1] + corners[2]) / 2f;
        }
    }

    private bool TimerShowing => timerTrack != null && timerTrack.gameObject.activeSelf;

    public Vector3 Bottom
    {
        get
        {
            background.rectTransform.GetWorldCorners(corners);
            return (corners[0] + corners[3]) / 2f;
        }
    }

    private Vector3 Tail
    {
        get
        {
            RectTransform rect = background.rectTransform;
            Rect area = rect.rect;
            return rect.TransformPoint(new Vector3(tailInset < 0f ? area.center.x : area.xMax - tailInset, area.yMin, 0f));
        }
    }

    public static string NameOf(Role role) => role == Role.Default ? null : Regex.Replace(role.ToString(), "(?<=[a-z])(?=[A-Z])", " ");

    public static UnityEngine.Sprite PortraitOf(Role role)
    {
        if (role == Role.Default || !NpcWorld.Instance.TryGetNpc(role, out InternalState npc)) return null;
        foreach (var part in npc.GetComponentsInChildren<SpriteRenderer>(true))
            if (part.name == "Idle" && part.transform.parent.name == "Main") return part.sprite;
        return null;
    }

    // just above the speaker's head, from its renderers
    public Vector3 HeadOf(Transform speaker)
    {
        float top = float.NegativeInfinity;
        foreach (var part in speaker.GetComponentsInChildren<Renderer>())
            if (part is not ParticleSystemRenderer && !part.TryGetComponent<TMP_Text>(out _)) top = Mathf.Max(top, part.bounds.max.y);
        if (float.IsNegativeInfinity(top)) return speaker.position + fallbackOffset;
        return new Vector3(speaker.position.x, top + headGap, speaker.position.z);
    }

    // sits above this speaker every frame, moved up if it would cover another bubble
    // the head is measured once per line, so dancing or hopping doesn't shake the text
    public void PlaceAbove(Transform speaker)
    {
        if (!measured || speaker != this.speaker) headOffset = HeadOf(speaker) - speaker.position;
        measured = true;
        this.speaker = speaker;
        var head = speaker.position + headOffset;
        transform.position = head;
        transform.position += head - Tail;
    }

    void OnEnable() => visible.Add(this);
    void OnDisable() => visible.Remove(this);

    void LateUpdate()
    {
        if (laidOutFrame == Time.frameCount) return;
        laidOutFrame = Time.frameCount;
        LayoutAll();
    }

    // lower bubbles keep their spot, the rest move up until they stop overlapping and get pushed back on screen
    // rows of 40px then a fixed order, so bubbles at about the same height don't swap every frame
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

    // the background, plus the timer bar when it shows
    public Rect ScreenRect(Camera cam)
    {
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (var part in TimerShowing ? new[] { background.rectTransform, timerTrack.rectTransform } : new[] { background.rectTransform })
        {
            part.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                Vector2 point = cam.WorldToScreenPoint(corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    void Awake()
    {
        id = created++;
        baseSprite = background.sprite;
        if (namePlate != null) baseNamePlate = namePlate.sprite;
        baseTextColor = label.color;
        baseScale = transform.localScale;
        backgroundPosition = background.rectTransform.anchoredPosition;
        labelPosition = label.rectTransform.anchoredPosition;
        padding = -label.rectTransform.sizeDelta;
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax;
    }

    // revealed: the letters come from Reveal instead of the typewriter
    public void Show(ConversationLine line, bool revealed = false)
    {
        measured = false;
        FitTo(line.text);
        typewriter.enabled = !revealed;
        if (revealed)
        {
            textAnimator.SetText(line.text, true);
            shownLetters = 0;
        }
        else typewriter.ShowText(line.text);

        if (speakerName != null) speakerName.text = NameOf(line.speaker);
        if (portrait != null)
        {
            portrait.sprite = PortraitOf(line.speaker);
            portrait.enabled = portrait.sprite != null;
            if (portrait.enabled) FramePortrait();
        }

        background.color = !tintByType ? basicColor : line.type switch
        {
            BubbleType.Journal => journalColor,
            BubbleType.Song => songColor,
            BubbleType.Devil => devilColor,
            BubbleType.CanReply => shinyColor,
            _ => basicColor
        };
        SetShiny(line.type == BubbleType.CanReply);
        UseArt(line.speaker == Role.Devil ? BubbleType.Devil : line.type);
        SetTimer(-1f);
    }

    // after SetShiny, it puts the base sprite back
    private void UseArt(BubbleType type)
    {
        foreach (var other in typeArt)
            if (other.icon != null) other.icon.SetActive(false);
        int found = System.Array.FindIndex(typeArt, art => art.type == type);
        TypeArt chosen = found >= 0 ? typeArt[found] : default;
        if (chosen.box != null) background.sprite = chosen.box;
        if (namePlate != null) namePlate.sprite = chosen.namePlate != null ? chosen.namePlate : baseNamePlate;
        label.color = found >= 0 ? chosen.textColor : baseTextColor;
        if (chosen.icon != null) chosen.icon.SetActive(true);
    }

    private void FramePortrait()
    {
        float height = ((RectTransform)portrait.rectTransform.parent).rect.height;
        Vector2 size = portrait.sprite.rect.size;
        portrait.rectTransform.sizeDelta = size * (height / (size.y * portraitCrop));
    }

    // typed out for age seconds; a smaller age takes letters away, as when rewinding
    public void Reveal(float age)
    {
        int letters = Mathf.Clamp(Mathf.FloorToInt(age * lettersPerSecond), 0, textAnimator.CharactersCount);
        if (letters == shownLetters) return;
        for (int i = Mathf.Min(letters, shownLetters); i < Mathf.Max(letters, shownLetters); i++) textAnimator.SetVisibilityChar(i, i < letters);
        shownLetters = letters;
    }

    // the whole bubble: box, text, name, timer and sparkles
    public void SetAlpha(float alpha)
    {
        if (group == null)
        {
            if (alpha >= 1f) return;
            group = gameObject.AddComponent<CanvasGroup>();
        }
        group.alpha = alpha;
    }

    // 0 to 1 as the line runs out, negative hides the bar (lines that wait for the player)
    public void SetTimer(float progress)
    {
        if (progress < 0f)
        {
            if (timerTrack != null) timerTrack.gameObject.SetActive(false);
            return;
        }
        if (timerTrack == null) CreateTimer();
        timerTrack.gameObject.SetActive(true);
        timerFill.color = shiny ? shinyTimerColor : timerColor;
        timerFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(progress), 1f, 1f);
    }

    // child of the background so it follows its size and the shiny bob
    private void CreateTimer()
    {
        timerTrack = NewImage("Timer", background.transform, timerTrackColor);
        var track = timerTrack.rectTransform;
        track.anchorMin = Vector2.up;
        track.anchorMax = Vector2.one;
        track.pivot = new Vector2(0.5f, 0f);
        track.anchoredPosition = new Vector2(0f, timerGap);
        track.sizeDelta = new Vector2(0f, timerHeight);

        timerFill = NewImage("Fill", track, timerColor);
        var fill = timerFill.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.sizeDelta = Vector2.zero;
    }

    // shares the background's material, so these draw the same way it does (e.g. over the scene)
    private Image NewImage(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.gameObject.layer = gameObject.layer;
        image.color = color;
        image.raycastTarget = false;
        image.material = background.material;
        return image;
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

    // the label stretches with the root, the background gets sized to match
    private void FitTo(string text)
    {
        var size = label.GetPreferredValues(Regex.Replace(text, "<[^>]*>", ""), maxTextWidth, 0f);
        var root = (RectTransform)transform;
        Vector2 fitted = new Vector2(Mathf.Clamp(size.x + 1f, minTextWidth, maxTextWidth), size.y) + padding;
        root.sizeDelta = new Vector2(fitted.x, Mathf.Max(fitted.y, minHeight));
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
            var sparkle = NewImage("Sparkle", transform, sparkleColor);
            sparkle.sprite = sparkleSprite;
            sparkle.rectTransform.sizeDelta = Vector2.one * sparkleSize;
            sparkles[i] = sparkle;
        }
    }
}
