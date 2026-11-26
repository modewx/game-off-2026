using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Febucci.TextAnimatorForUnity.TextMeshPro;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SongMenuView : MonoBehaviour
{
    public struct Entry
    {
        public string text;
        public string from;
        public UnityEngine.Sprite icon;
    }

    public struct SongOption
    {
        public string title;
        public string reason;
        public bool pickable;
    }

    public class CardPointer : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Action entered;
        public Action clicked;
        public void OnPointerEnter(PointerEventData eventData) => entered?.Invoke();
        public void OnPointerClick(PointerEventData eventData) => clicked?.Invoke();
    }

    private sealed class Card
    {
        public RectTransform rect;
        public Vector2 home;
        public float slide;
        public float delay;
        public float bob;
        public Image outline;
        public Color accent;
        public RectTransform[] sparkles;
    }

    private const float Width = 1920f;
    private const float Height = 1080f;
    private const float ColumnWidth = 700f;
    private const float ColumnX = 480f;
    private const float Gap = 18f;
    private const float Icon = 76f;
    private static readonly Vector2 Padding = new(26f, 20f);
    private static readonly Color TextColor = new(0.96f, 0.94f, 1f);

    private SpeechBubble style;
    private RectTransform root;
    private Image backdrop;
    private readonly List<Card> cards = new();
    private readonly List<Card> songs = new();
    private readonly List<int> songIndex = new();
    private readonly List<RectTransform> ring = new();
    private ScrollRect songScroll;
    private Action<int> choose;
    private int selected = -1;
    private float openedAt;

    public static SongMenuView Create(SpeechBubble style)
    {
        var host = new GameObject("Song Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = host.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(Width, Height);
        scaler.matchWidthOrHeight = 0.5f;

        var view = host.AddComponent<SongMenuView>();
        view.style = style;
        view.root = (RectTransform)host.transform;
        view.backdrop = NewImage("Backdrop", view.root, null, new Color(0.04f, 0.02f, 0.07f, 0.85f));
        Stretch(view.backdrop.rectTransform);
        host.SetActive(false);
        return view;
    }

    public void Show(string devilLine, IReadOnlyList<Entry> journal, IReadOnlyList<SongOption> options, int coherence, int maxCoherence, Action<int> onChoose)
    {
        gameObject.SetActive(true);
        Clear();
        choose = onChoose;
        float top = Height * 0.5f - 50f;

        if (!string.IsNullOrWhiteSpace(devilLine))
        {
            Color devil = Color.Lerp(style.DevilColor, Color.white, 0.25f);
            top -= AddCard(root, devilLine, null, null, 30f, 1100f, new Vector2(0f, top), 0f, 0f,
                new Color(0.2f, 0.04f, 0.28f, 0.96f), devil, false) + 30f;
        }

        Title("Journal", new Vector2(-ColumnX, top - 30f));
        Title("Songs", new Vector2(ColumnX, top - 30f));
        AddRing(new Vector2(ColumnX + ColumnWidth * 0.5f - 34f, top - 30f), coherence, maxCoherence);
        top -= 80f;
        float bottom = -Height * 0.5f + 50f;

        RectTransform journalContent = Column(new Vector2(-ColumnX, top), top - bottom, out _);
        float y = 0f;
        var speakers = new List<string>();
        foreach (Entry entry in journal)
            if (!speakers.Contains(entry.from ?? "")) speakers.Add(entry.from ?? "");
        if (speakers.Remove("")) speakers.Add("");
        foreach (string speaker in speakers)
        {
            List<Entry> notes = new List<Entry>(journal).FindAll(entry => (entry.from ?? "") == speaker);
            if (speaker != "")
                y += AddCard(journalContent, $"<b>{speaker}</b>", null, notes[0].icon, 30f, ColumnWidth - 20f, new Vector2(0f, -y), -70f, 0f,
                    new Color(0.12f, 0.16f, 0.32f, 0.98f), style.JournalColor, false) + Gap * 0.5f;
            foreach (Entry note in notes)
                y += AddCard(journalContent, note.text, null, null, 24f, ColumnWidth - 70f, new Vector2(speaker != "" ? 25f : 0f, -y), -70f, 3f,
                    new Color(0.08f, 0.11f, 0.22f, 0.95f), style.JournalColor, false) + Gap * 0.6f;
            y += Gap;
        }
        journalContent.sizeDelta = new Vector2(0f, y + 20f);

        RectTransform songContent = Column(new Vector2(ColumnX, top), top - bottom, out songScroll);
        y = 0f;
        for (int i = 0; i < options.Count; i++)
        {
            SongOption option = options[i];
            bool shiny = string.IsNullOrEmpty(option.reason);
            string text = shiny ? $"<wave>{option.title}</wave>" : $"{option.title}\n<size=70%><i>{option.reason}</i></size>";
            Color fill = shiny ? new Color(0.2f, 0.08f, 0.26f, 0.96f) : new Color(0.13f, 0.13f, 0.15f, 0.9f);
            Color accent = shiny ? style.ShinyColor : new Color(0.5f, 0.5f, 0.55f);
            y += AddCard(songContent, text, null, null, 28f, ColumnWidth - 20f, new Vector2(0f, -y), 70f, shiny ? 5f : 0f,
                fill, accent, shiny) + Gap;
            if (!shiny || !option.pickable) continue;

            Card card = cards[cards.Count - 1];
            int index = i;
            songs.Add(card);
            songIndex.Add(index);
            int position = songs.Count - 1;
            var pointer = card.rect.gameObject.AddComponent<CardPointer>();
            pointer.entered = () => selected = position;
            pointer.clicked = () => choose?.Invoke(index);
        }
        songContent.sizeDelta = new Vector2(0f, y + 20f);

        selected = songs.Count > 0 ? 0 : -1;
        openedAt = Time.unscaledTime;
    }

    public void ShowCaught(string message)
    {
        gameObject.SetActive(true);
        Clear();
        choose = null;
        AddCard(root, $"<shake>{message}</shake>", null, null, 60f, 900f, new Vector2(0f, 110f), 0f, 0f,
            new Color(0.3f, 0.03f, 0.05f, 0.97f), new Color(1f, 0.2f, 0.2f), false);
        openedAt = Time.unscaledTime;
    }

    public void Hide() => gameObject.SetActive(false);

    void Update()
    {
        float now = Time.unscaledTime;
        float since = now - openedAt;
        backdrop.color = new Color(backdrop.color.r, backdrop.color.g, backdrop.color.b, 0.85f * Mathf.Clamp01(since / 0.2f));

        HandleKeys();

        for (int i = 0; i < cards.Count; i++)
        {
            Card card = cards[i];
            float enter = Mathf.Clamp01((since - card.delay) / 0.35f);
            bool focused = selected >= 0 && selected < songs.Count && songs[selected] == card;
            float slide = (1f - Mathf.SmoothStep(0f, 1f, enter)) * card.slide;
            card.rect.anchoredPosition = card.home + new Vector2(slide, card.bob * Mathf.Sin(now * 2.2f + i * 0.9f));
            card.rect.localScale = Vector3.one * EaseOutBack(enter) * (focused ? 1.05f : 1f);

            float glow = focused ? 1f : 0.55f + 0.25f * Mathf.Sin(now * 2.5f + i);
            card.outline.color = new Color(card.accent.r, card.accent.g, card.accent.b, glow);
            if (card.sparkles == null) continue;
            for (int s = 0; s < card.sparkles.Length; s++)
            {
                RectTransform sparkle = card.sparkles[s];
                sparkle.localScale = Vector3.one * Mathf.Abs(Mathf.Sin(now * 3f + s * 1.7f + i)) * (focused ? 1.3f : 0.9f);
                sparkle.localRotation = Quaternion.Euler(0f, 0f, 45f + now * 90f);
            }
        }

        for (int s = 0; s < ring.Count; s++)
            ring[s].localScale = Vector3.one * EaseOutBack(Mathf.Clamp01((since - 0.2f - s * 0.02f) / 0.25f));
    }

    private void HandleKeys()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null || songs.Count == 0) return;
        int before = selected;
        if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) selected = (selected + 1) % songs.Count;
        if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) selected = (selected - 1 + songs.Count) % songs.Count;
        if (selected != before) KeepVisible(songs[selected]);
        if ((keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) && selected >= 0)
            choose?.Invoke(songIndex[selected]);
    }

    private void KeepVisible(Card card)
    {
        RectTransform content = songScroll.content;
        float view = songScroll.viewport.rect.height;
        float cardTop = -card.home.y;
        float cardBottom = cardTop + card.rect.sizeDelta.y;
        float scroll = content.anchoredPosition.y;
        if (cardTop < scroll) scroll = cardTop;
        else if (cardBottom > scroll + view) scroll = cardBottom - view;
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(scroll, 0f, Mathf.Max(0f, content.sizeDelta.y - view)));
    }

    private void Clear()
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            if (root.GetChild(i) != backdrop.transform) Destroy(root.GetChild(i).gameObject);
        cards.Clear();
        songs.Clear();
        songIndex.Clear();
        ring.Clear();
        selected = -1;
    }

    private RectTransform Column(Vector2 topCenter, float height, out ScrollRect scroll)
    {
        Image viewportImage = NewImage("Column", root, null, Color.clear);
        RectTransform viewport = viewportImage.rectTransform;
        viewport.pivot = new Vector2(0.5f, 1f);
        viewport.anchoredPosition = topCenter;
        viewport.sizeDelta = new Vector2(ColumnWidth, height);
        viewport.gameObject.AddComponent<RectMask2D>().padding = new Vector4(-12f, 0f, -12f, 0f);

        RectTransform content = NewChild("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;

        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        return content;
    }

    private float AddCard(RectTransform parent, string text, string from, UnityEngine.Sprite icon, float fontSize, float width, Vector2 topCenter,
        float slide, float bob, Color fill, Color accent, bool shiny)
    {
        Image panel = NewImage("Card", parent, ProceduralSprites.Panel, fill);
        panel.type = Image.Type.Sliced;
        RectTransform rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = parent == root ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        bool hasIcon = icon != null;
        bool hasFrom = !string.IsNullOrEmpty(from);
        float textLeft = Padding.x + (hasIcon ? Icon + 16f : 0f);
        float textWidth = width - textLeft - Padding.x;
        float fromHeight = hasFrom ? 30f : 0f;

        TextMeshProUGUI label = NewText("Label", rect, fontSize, hasIcon ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
        float textHeight = label.GetPreferredValues(Regex.Replace(text, "<[^>]*>", ""), textWidth, 0f).y;
        float height = Mathf.Max(textHeight + fromHeight, hasIcon ? Icon : 0f) + Padding.y * 2f;
        rect.sizeDelta = new Vector2(width, height);
        Place(label.rectTransform, textLeft, Padding.y + fromHeight, textWidth, height - Padding.y * 2f - fromHeight);
        label.gameObject.AddComponent<TextAnimator_TMP>().SetText(text);

        if (hasFrom)
        {
            TextMeshProUGUI name = NewText("From", rect, 20f, hasIcon ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
            name.text = from;
            name.color = accent;
            name.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
            Place(name.rectTransform, textLeft, Padding.y, textWidth, fromHeight);
        }

        if (hasIcon)
        {
            Image frame = NewImage("Portrait", rect, ProceduralSprites.Panel, new Color(1f, 1f, 1f, 0.08f));
            frame.type = Image.Type.Sliced;
            Place(frame.rectTransform, Padding.x, (height - Icon) * 0.5f, Icon, Icon);
            Image portrait = NewImage("Icon", frame.rectTransform, icon, Color.white);
            portrait.preserveAspect = true;
            Stretch(portrait.rectTransform);
            portrait.rectTransform.offsetMin = Vector2.one * 6f;
            portrait.rectTransform.offsetMax = -Vector2.one * 6f;
        }

        Image outline = NewImage("Outline", rect, ProceduralSprites.Outline, accent);
        outline.type = Image.Type.Sliced;
        Stretch(outline.rectTransform);

        cards.Add(new Card
        {
            rect = rect, home = topCenter, slide = slide, delay = cards.Count * 0.04f, bob = bob,
            outline = outline, accent = accent, sparkles = shiny ? AddSparkles(rect) : null,
        });
        return height;
    }

    private RectTransform[] AddSparkles(RectTransform card)
    {
        const int count = 5;
        var sparkles = new RectTransform[count];
        for (int i = 0; i < count; i++)
        {
            Image sparkle = NewImage("Sparkle", card, ProceduralSprites.Square, style.SparkleColor);
            RectTransform rect = sparkle.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2((i + 0.5f) / count, i % 2 == 0 ? 1f : 0f);
            rect.sizeDelta = Vector2.one * 12f;
            rect.anchoredPosition = Vector2.zero;
            sparkles[i] = rect;
        }
        return sparkles;
    }

    private void Title(string text, Vector2 center)
    {
        TextMeshProUGUI title = NewText(text, root, 44f, TextAlignmentOptions.Center);
        title.rectTransform.anchoredPosition = center;
        title.rectTransform.sizeDelta = new Vector2(ColumnWidth, 64f);
        title.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
        title.text = text;
    }

    private void AddRing(Vector2 center, int coherence, int maxCoherence)
    {
        const int segments = 12;
        int kept = maxCoherence > 0 ? Mathf.RoundToInt(segments * Mathf.Clamp01(coherence / (float)maxCoherence)) : segments;
        Color color = Color.Lerp(Color.white, new Color(1f, 0.15f, 0.1f), 1f - kept / (float)segments);
        for (int i = 0; i < segments; i++)
        {
            float angle = Mathf.PI * 0.5f - i * Mathf.PI * 2f / segments;
            Image segment = NewImage("Coherence", root, ProceduralSprites.Square, i < kept ? color : new Color(1f, 1f, 1f, 0.15f));
            RectTransform rect = segment.rectTransform;
            rect.anchoredPosition = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 24f;
            rect.sizeDelta = new Vector2(15f, 6f);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
            rect.localScale = Vector3.zero;
            ring.Add(rect);
        }
    }

    private TextMeshProUGUI NewText(string name, Transform parent, float size, TextAlignmentOptions alignment)
    {
        var text = NewChild(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = style.Font;
        text.fontSize = size;
        text.color = TextColor;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static Image NewImage(string name, Transform parent, UnityEngine.Sprite sprite, Color color)
    {
        var image = NewChild(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = name is "Card" or "Column" or "Backdrop";
        return image;
    }

    private static RectTransform NewChild(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        child.SetParent(parent, false);
        return child;
    }

    private static void Place(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static float EaseOutBack(float x)
    {
        const float overshoot = 1.70158f;
        float t = x - 1f;
        return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
    }
}
