using Febucci.TextAnimatorForUnity;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SongLyrics : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] TypewriterComponent typewriter;
    [SerializeField] CanvasGroup group;
    [SerializeField] EventReference jingle;
    [Tooltip("The shortest the whole performance lasts. Long lyrics take as long as they need to type.")]
    [SerializeField] float seconds = 5f;
    [Tooltip("Once the last line is typed, the poem stays at least this long.")]
    [SerializeField] float holdSeconds = 1f;
    [SerializeField] float fadeSeconds = 0.6f;
    [SerializeField, Range(0.4f, 1f)] float titleSize = 0.7f;
    [SerializeField] Color titleColor = new(1f, 0.85f, 0.45f);
    [Header("Sparkles")]
    [Tooltip("Empty: a plain diamond.")]
    [SerializeField] UnityEngine.Sprite sparkleSprite;
    [Tooltip("Empty: UI/Default, hidden behind walls like the scene.")]
    [SerializeField] Material sparkleMaterial;
    [SerializeField] Color sparkleColor = new(1f, 0.97f, 0.75f);
    [SerializeField] int sparkleCount = 10;
    [SerializeField] float sparkleSize = 26f;
    [Tooltip("How far out from the poem they twinkle.")]
    [SerializeField] float sparklePadding = 40f;

    private RectTransform[] sparkles;
    private float startedAt;
    private float typedAt;

    public bool Playing => gameObject.activeSelf;

    void Awake()
    {
        typewriter.onTextShowed.AddListener(() => typedAt = Time.unscaledTime);
        sparkles = new RectTransform[sparkleCount];
        for (int i = 0; i < sparkleCount; i++) sparkles[i] = NewSparkle();
    }

    // the poem grows up from bottom
    public void Play(Song song, Vector3 bottom)
    {
        transform.position = bottom;
        group.alpha = 1f;
        startedAt = Time.unscaledTime;
        typedAt = -1f;
        gameObject.SetActive(true);
        typewriter.ShowText(Poem(song));
        Sfx.Play(jingle, bottom);
    }

    void Update()
    {
        Twinkle();
        if (typedAt < 0f) return;
        float fadeFrom = Mathf.Max(typedAt + holdSeconds, startedAt + seconds - fadeSeconds);
        float fade = Mathf.Clamp01((Time.unscaledTime - fadeFrom) / fadeSeconds);
        group.alpha = 1f - fade;
        if (fade >= 1f) gameObject.SetActive(false);
    }

    private string Poem(Song song)
    {
        string title = $"<size={titleSize * 100f:0}%><color=#{ColorUtility.ToHtmlStringRGB(titleColor)}><smallcaps>{song.Title}</smallcaps></color></size>";
        string verses = string.IsNullOrWhiteSpace(song.Lyrics) ? "" : song.Lyrics.Trim();
        return verses.Length == 0 ? title : $"{title}\n\n{verses}";
    }

    // Around the poem, twinkling like the sparkles of a CanReply bubble.
    private void Twinkle()
    {
        Bounds poem = label.textBounds;
        Vector2 reach = (Vector2)poem.extents + Vector2.one * sparklePadding;
        float t = Time.unscaledTime;
        for (int i = 0; i < sparkles.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / sparkles.Length;
            RectTransform sparkle = sparkles[i];
            sparkle.localPosition = poem.center + new Vector3(Mathf.Cos(angle) * reach.x, Mathf.Sin(angle) * reach.y, 0f);
            sparkle.localScale = Vector3.one * Mathf.Abs(Mathf.Sin(t * 3f + i * 1.7f));
            sparkle.localRotation = Quaternion.Euler(0f, 0f, 45f + t * 90f);
        }
    }

    private RectTransform NewSparkle()
    {
        var sparkle = new GameObject("Sparkle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        sparkle.transform.SetParent(label.transform, false);
        sparkle.gameObject.layer = gameObject.layer;
        sparkle.sprite = sparkleSprite;
        sparkle.material = sparkleMaterial;
        sparkle.color = sparkleColor;
        sparkle.raycastTarget = false;
        sparkle.rectTransform.sizeDelta = Vector2.one * sparkleSize;
        return sparkle.rectTransform;
    }
}
