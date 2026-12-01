using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// every random is drawn and every cluster laid out when it starts, then the clock alone plays it back
public class ConstellationCredits : MonoBehaviour
{
    [SerializeField] CreditsData data;
    [SerializeField] TMP_Text textPrefab;
    [Header("Title")]
    [SerializeField] float titleSize = 110f;
    [Tooltip("From the middle of the screen to past its top.")]
    [SerializeField] float titleSeconds = 6f;
    [Header("Stars")]
    [SerializeField] float firstStarDelay = 2f;
    [SerializeField] Vector2Int starCount = new(30, 60);
    [Tooltip("The background stars keep appearing over this long.")]
    [SerializeField] float starSpreadSeconds = 4f;
    [SerializeField] float starGrowSeconds = 1f;
    [Tooltip("A star is as wide as its text's font size times this.")]
    [SerializeField] float starPerFontSize = 0.8f;
    [SerializeField] Color starColor = new(1f, 0.97f, 0.85f);
    [SerializeField] float twinkleSpeed = 2f;
    [Header("Authors")]
    [SerializeField] Vector2 nameSize = new(52f, 68f);
    [Tooltip("The name shows at its font size, then grows by this.")]
    [SerializeField] Vector2 nameGrow = new(1.15f, 1.4f);
    [SerializeField] float nameGrowSeconds = 1f;
    [Header("Contributions")]
    [SerializeField] Vector2 contributionSize = new(26f, 34f);
    [SerializeField] Color contributionColor = new(1f, 0.95f, 0.85f);
    [SerializeField] float maxLineWidth = 420f;
    [SerializeField] float lettersPerSecond = 30f;
    [SerializeField] Vector2 contributionPause = new(0.1f, 0.4f);
    [Tooltip("Kept between texts, and between clusters.")]
    [SerializeField] float gap = 24f;
    [Header("Clusters")]
    [Tooltip("From one cluster starting to the next.")]
    [SerializeField] Vector2 clusterDelay = new(3f, 5f);
    [Tooltip("How long a cluster stays once its last contribution is typed.")]
    [SerializeField] Vector2 disappearTime = new(6f, 10f);
    [SerializeField] float fadeSeconds = 1.5f;
    [Tooltip("Each star and text starts fading somewhere in this, so a cluster goes out piece by piece.")]
    [SerializeField] float fadeStagger = 1.5f;
    [Tooltip("Kept clear around the screen's edge.")]
    [SerializeField] float margin = 60f;
    [Header("End")]
    [SerializeField] float thanksSize = 80f;
    [SerializeField] float thanksSeconds = 4f;

    private const float appear = 0.4f;

    private class Piece
    {
        public string text;
        public Color color;
        public float font, grow = 1f, diameter;
        public Vector2 size;
        public Rect rect; // star plus grown text
        public float starAt, textAt, typeRate, fadeAt = float.MaxValue;
        public Vector2 seed;
        public Image star;
        public TMP_Text label;
    }

    private class Cluster
    {
        public readonly List<Piece> pieces = new();
        public Rect bounds;
        public float endsAt;
    }

    private readonly List<Piece> pieces = new();
    private TMP_Text title, thanks, measure;
    private UnityEngine.Sprite shape;
    private Rect area;
    private float startedAt = -1f, thanksAt, endsAt;

    public bool Playing => startedAt >= 0f && Time.unscaledTime - startedAt < endsAt;

    public void Play()
    {
        if (shape == null) shape = StarField.Shape(64);
        area = ((RectTransform)transform).rect;
        measure = NewText("", 10f, Color.clear);
        Plan();
        foreach (var piece in pieces) Build(piece);
        title = NewTitle(data.title, titleSize);
        thanks = NewTitle(data.thanks, thanksSize);
        startedAt = Time.unscaledTime;
        Update();
    }

    private void Plan()
    {
        var inner = new Rect(area.xMin + margin, area.yMin + margin, area.width - 2f * margin, area.height - 2f * margin);
        int stars = Random.Range(starCount.x, starCount.y + 1);
        for (int i = 0; i < stars; i++)
        {
            float diameter = Range(contributionSize) * starPerFontSize;
            var spot = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
            pieces.Add(new Piece { diameter = diameter, rect = new Rect(spot, Vector2.one * diameter), seed = Seed(),
                starAt = firstStarDelay + Random.value * starSpreadSeconds });
        }

        float t = titleSeconds;
        var shown = new List<Cluster>();
        foreach (var author in Shuffled(data.authors))
        {
            var cluster = Arrange(author);
            t += Range(clusterDelay);
            var at = Fit(cluster, inner, shown, ref t);
            foreach (var piece in cluster.pieces) piece.rect.center += at;
            cluster.bounds.center += at;
            Schedule(cluster, t);
            shown.Add(cluster);
            pieces.AddRange(cluster.pieces);
        }
        thanksAt = titleSeconds;
        foreach (var cluster in shown) thanksAt = Mathf.Max(thanksAt, cluster.endsAt + 0.5f);
        endsAt = thanksAt + fadeSeconds + thanksSeconds;
    }

    // the name in the middle and its contributions around it, at their final sizes
    private Cluster Arrange(CreditsData.Author author)
    {
        var cluster = new Cluster();
        var name = Measure(author.authorName, Range(nameSize), Range(nameGrow), 100000f, Color.white);
        name.rect.center = Vector2.zero;
        cluster.pieces.Add(name);
        cluster.bounds = name.rect;
        var taken = new List<Rect> { name.rect };
        float radius = name.rect.size.magnitude / 2f + gap;
        foreach (var line in author.contributions)
        {
            var piece = Measure(line, Range(contributionSize), 1f, maxLineWidth, contributionColor);
            piece.rect.center = Around(piece.rect.size, taken, radius);
            taken.Add(piece.rect);
            cluster.pieces.Add(piece);
            cluster.bounds = Rect.MinMaxRect(Mathf.Min(cluster.bounds.xMin, piece.rect.xMin), Mathf.Min(cluster.bounds.yMin, piece.rect.yMin),
                Mathf.Max(cluster.bounds.xMax, piece.rect.xMax), Mathf.Max(cluster.bounds.yMax, piece.rect.yMax));
        }
        return cluster;
    }

    // a free spot around the name for a star and its text of this size
    private Vector2 Around(Vector2 size, List<Rect> taken, float radius)
    {
        // TODO(human): try random angles at the radius, keep the first spot Free() accepts, grow the radius when crowded
        var last = taken[^1];
        return new Vector2(radius + size.x / 2f, last.yMin - gap - size.y / 2f);
    }

    // somewhere on screen clear of the clusters still showing at t, else t waits for one of them to go
    private Vector2 Fit(Cluster cluster, Rect inner, List<Cluster> shown, ref float t)
    {
        while (true)
        {
            float now = t;
            var showing = shown.FindAll(other => other.endsAt > now);
            var taken = showing.ConvertAll(other => other.bounds);
            Vector2 min = inner.min - cluster.bounds.min, max = inner.max - cluster.bounds.max;
            for (int tries = 0; tries < 60; tries++)
            {
                var at = new Vector2(max.x < min.x ? (min.x + max.x) / 2f : Random.Range(min.x, max.x),
                    max.y < min.y ? (min.y + max.y) / 2f : Random.Range(min.y, max.y));
                var placed = cluster.bounds;
                placed.center += at;
                if (Free(placed, taken)) return at;
            }
            if (showing.Count == 0) return (min + max) / 2f;
            t = float.MaxValue;
            foreach (var other in showing) t = Mathf.Min(t, other.endsAt);
        }
    }

    private bool Free(Rect rect, List<Rect> taken) => taken.TrueForAll(other =>
        !new Rect(other.x - gap, other.y - gap, other.width + 2f * gap, other.height + 2f * gap).Overlaps(rect));

    // star, then the name shows and grows, then each contribution's star and typing in turn
    private void Schedule(Cluster cluster, float t)
    {
        for (int i = 0; i < cluster.pieces.Count; i++)
        {
            var piece = cluster.pieces[i];
            piece.starAt = t;
            piece.textAt = t + starGrowSeconds;
            if (i == 0) t = piece.textAt + appear + nameGrowSeconds;
            else
            {
                piece.typeRate = lettersPerSecond;
                t = piece.textAt + piece.text.Length / lettersPerSecond + Range(contributionPause);
            }
        }
        float fade = t + Range(disappearTime);
        foreach (var piece in cluster.pieces) piece.fadeAt = fade + Random.value * fadeStagger;
        cluster.endsAt = fade + fadeStagger + fadeSeconds;
    }

    void Update()
    {
        if (startedAt < 0f) return;
        float t = Time.unscaledTime - startedAt;
        float rise = Mathf.Clamp01(t / titleSeconds);
        title.rectTransform.anchoredPosition = new Vector2(0f, rise * rise * (area.height / 2f + titleSize * 2f));
        foreach (var piece in pieces) Draw(piece, t);
        thanks.alpha = Mathf.Clamp01((t - thanksAt) / fadeSeconds);
    }

    private void Draw(Piece piece, float t)
    {
        float fade = 1f - Mathf.Clamp01((t - piece.fadeAt) / fadeSeconds);
        float twinkle = 0.5f + 0.5f * Mathf.Sin(t * twinkleSpeed * (0.6f + piece.seed.x) + piece.seed.y * 40f);
        piece.star.rectTransform.sizeDelta = Vector2.one * (piece.diameter * Mathf.SmoothStep(0f, 1f, (t - piece.starAt) / starGrowSeconds));
        piece.star.color = new Color(starColor.r, starColor.g, starColor.b, starColor.a * (0.4f + 0.6f * twinkle) * fade);
        if (piece.label == null) return;
        float shown = t - piece.textAt;
        piece.label.maxVisibleCharacters = shown < 0f ? 0 : piece.typeRate > 0f ? Mathf.FloorToInt(shown * piece.typeRate) : 99999;
        piece.label.alpha = fade * (piece.typeRate > 0f ? 1f : Mathf.Clamp01(shown / appear));
        piece.label.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, piece.grow, Mathf.SmoothStep(0f, 1f, (shown - appear) / nameGrowSeconds));
    }

    private Piece Measure(string text, float font, float grow, float width, Color color)
    {
        measure.fontSize = font;
        var size = measure.GetPreferredValues(text, width, 0f);
        var piece = new Piece { text = text, color = color, font = font, grow = grow, size = new Vector2(size.x + 1f, size.y),
            diameter = font * grow * starPerFontSize, seed = Seed() };
        piece.rect.size = new Vector2(piece.diameter * 1.4f + piece.size.x * grow, Mathf.Max(piece.diameter, piece.size.y * grow));
        return piece;
    }

    // the star on the left of its footprint, the text right of it
    private void Build(Piece piece)
    {
        piece.star = new GameObject("Star", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        piece.star.transform.SetParent(transform, false);
        piece.star.sprite = shape;
        piece.star.raycastTarget = false;
        piece.star.rectTransform.anchoredPosition = new Vector2(piece.rect.xMin + piece.diameter / 2f, piece.rect.center.y);
        if (piece.text == null) return;
        piece.label = NewText(piece.text, piece.font, piece.color);
        piece.label.rectTransform.sizeDelta = piece.size;
        piece.label.rectTransform.anchoredPosition = new Vector2(piece.rect.xMin + piece.diameter * 1.4f, piece.rect.center.y);
    }

    private TMP_Text NewText(string text, float font, Color color)
    {
        var label = Instantiate(textPrefab, transform);
        label.text = text;
        label.fontSize = font;
        label.color = color;
        return label;
    }

    private TMP_Text NewTitle(string text, float font)
    {
        var label = NewText(text, font, Color.white);
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.pivot = Vector2.one * 0.5f;
        label.rectTransform.sizeDelta = new Vector2(area.width, font * 2f);
        return label;
    }

    private static Vector2 Seed() => new(Random.value, Random.value);
    private static float Range(Vector2 range) => Random.Range(range.x, range.y);

    private static List<T> Shuffled<T>(List<T> list)
    {
        var copy = new List<T>(list);
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }
        return copy;
    }
}
