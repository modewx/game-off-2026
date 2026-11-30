using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CoherenceHud : MonoBehaviour
{
    private const float HeartSize = 46f;
    private const float HeartGap = 26f;
    private const float Margin = 36f;
    private const float PopSeconds = 0.3f;
    private const float FadeSeconds = 0.8f;

    private sealed class Heart
    {
        public RectTransform root;
        public RectTransform empty;
        public RectTransform fill;
        public Image[] emptyParts;
        public Image[] fillParts;
        public bool full;
        public float changedAt = float.NegativeInfinity;
    }

    private SongMenu menu;
    private CharacterEffects look;
    private readonly List<Heart> hearts = new();

    public static CoherenceHud Create(SongMenu menu, CharacterEffects look)
    {
        var host = new GameObject("Coherence HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 102;
        var scaler = host.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var hud = host.AddComponent<CoherenceHud>();
        hud.menu = menu;
        hud.look = look;
        for (int i = 0; i < menu.StartCoherence; i++) hud.hearts.Add(hud.NewHeart(i));
        return hud;
    }

    void Update()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < hearts.Count; i++)
        {
            Heart heart = hearts[i];
            bool full = i < menu.Coherence;
            if (full != heart.full)
            {
                heart.full = full;
                heart.changedAt = now;
            }

            float pop = full ? EaseOutBack(Mathf.Clamp01((now - heart.changedAt) / PopSeconds)) : 1f;
            heart.root.localScale = Vector3.one * HeartSize * pop;
            heart.empty.localScale = Vector3.one * look.EmptyHeartScale;
            Tint(heart.emptyParts, look.EmptyHeartColor, 1f);

            float breakTime = full ? 0f : now - heart.changedAt;
            bool showing = breakTime < look.HeartBeatSeconds + FadeSeconds;
            heart.fill.gameObject.SetActive(showing);
            if (!showing) continue;

            var (flash, alpha) = HeartShape.Pose(heart.fill, heart.fillParts, breakTime, look.HeartBeatSeconds, FadeSeconds);
            Tint(heart.fillParts, Color.Lerp(look.HeartColor, Color.white, flash), alpha);
        }
    }

    private Heart NewHeart(int index)
    {
        RectTransform root = NewChild("Heart", transform);
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.sizeDelta = Vector2.one;
        root.anchoredPosition = new Vector2(Margin + HeartSize * 0.8f + index * (HeartSize + HeartGap), -(Margin + HeartSize * 0.7f));
        RectTransform empty = NewChild("Empty", root);
        RectTransform fill = NewChild("Fill", root);
        return new Heart { root = root, empty = empty, fill = fill, emptyParts = NewParts(empty), fillParts = NewParts(fill) };
    }

    private static Image[] NewParts(RectTransform parent)
    {
        var parts = new Image[HeartShape.Parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var (size, position) = HeartShape.Parts[i];
            RectTransform part = NewChild("Part", parent);
            part.sizeDelta = Vector2.one;
            part.localScale = new Vector3(size.x, size.y, 1f);
            part.localPosition = position;
            part.localRotation = Quaternion.Euler(0f, 0f, HeartShape.Angle);
            parts[i] = part.gameObject.AddComponent<Image>();
            parts[i].raycastTarget = false;
        }
        return parts;
    }

    private static void Tint(Image[] parts, Color color, float alpha)
    {
        color.a *= alpha;
        foreach (Image part in parts) part.color = color;
    }

    private static RectTransform NewChild(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        child.SetParent(parent, false);
        return child;
    }

    private static float EaseOutBack(float x)
    {
        const float overshoot = 1.70158f;
        float t = x - 1f;
        return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
    }
}
