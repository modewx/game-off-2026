using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScreenFade : MonoBehaviour
{
    private const float SavedHoldSeconds = 1.5f;
    private const float SavedFadeSeconds = 0.4f;
    private const int WheelDots = 8;
    private const float WheelRadius = 10f;
    private const float WheelDotSize = 4f;
    private const float WheelStepsPerSecond = 10f;

    private static ScreenFade instance;

    private CanvasGroup group;
    private float target;
    private float seconds;
    private float wait;
    private CanvasGroup saved;
    private Transform wheel;
    private bool saving;
    private float savedLeft;

    public static float Alpha => instance != null ? instance.group.alpha : 0f;

    public static void To(float alpha, float seconds = 0f, float wait = 0f, bool saving = false)
    {
        if (instance == null) instance = ScreenFade.Create();
        if (alpha > 0f) instance.saving = saving;
        else if ((saving || instance.saving) && seconds > 0f && instance.group.alpha >= 1f) instance.savedLeft = wait + seconds + SavedHoldSeconds;
        instance.target = alpha;
        instance.seconds = seconds;
        instance.wait = wait;
        if (seconds <= 0f) instance.group.alpha = alpha;
    }

    void Update()
    {
        float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        wait -= delta;
        if (seconds > 0f && wait <= 0f) group.alpha = Mathf.MoveTowards(group.alpha, target, delta / seconds);
        savedLeft -= delta;
        saved.alpha = Mathf.MoveTowards(saved.alpha, savedLeft > 0f ? 1f : 0f, delta / SavedFadeSeconds);
        wheel.localEulerAngles = Vector3.back * (360f / WheelDots * (int)(Time.unscaledTime * WheelStepsPerSecond));
    }

    private static ScreenFade Create()
    {
        var host = new GameObject("Screen Fade", typeof(Canvas), typeof(CanvasGroup), typeof(Image), typeof(ScreenFade));
        var canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var black = host.GetComponent<Image>();
        black.color = Color.black;
        black.raycastTarget = false;
        var fade = host.GetComponent<ScreenFade>();
        fade.group = host.GetComponent<CanvasGroup>();
        fade.group.alpha = 0f;
        fade.group.blocksRaycasts = false;
        fade.saved = CreateSaved(host.transform);
        fade.wheel = CreateWheel(fade.saved.transform);
        return fade;
    }

    private static CanvasGroup CreateSaved(Transform parent)
    {
        var label = new GameObject("Progress Saved", typeof(CanvasGroup), typeof(TextMeshProUGUI));
        label.transform.SetParent(parent, false);
        var rect = (RectTransform)label.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-88f, 32f);
        rect.sizeDelta = new Vector2(480f, 48f);
        var text = label.GetComponent<TextMeshProUGUI>();
        if (Player.Runner != null) text.font = Player.Runner.BubblePrefab.Font;
        text.text = "Progress saved";
        text.fontSize = 28f;
        text.alignment = TextAlignmentOptions.Right;
        text.raycastTarget = false;
        var group = label.GetComponent<CanvasGroup>();
        group.ignoreParentGroups = true;
        group.alpha = 0f;
        group.blocksRaycasts = false;
        return group;
    }

    private static Transform CreateWheel(Transform parent)
    {
        var wheel = new GameObject("Wheel", typeof(RectTransform)).GetComponent<RectTransform>();
        wheel.SetParent(parent, false);
        wheel.anchorMin = wheel.anchorMax = new Vector2(1f, 0.5f);
        wheel.anchoredPosition = new Vector2(24f, 0f);
        wheel.sizeDelta = Vector2.zero;
        for (int i = 0; i < WheelDots; i++)
        {
            var dot = new GameObject("Dot", typeof(Image)).GetComponent<Image>();
            dot.transform.SetParent(wheel, false);
            float angle = -i * 360f / WheelDots;
            dot.rectTransform.sizeDelta = Vector2.one * WheelDotSize;
            dot.rectTransform.localEulerAngles = Vector3.forward * angle;
            dot.rectTransform.anchoredPosition = Quaternion.Euler(0f, 0f, angle) * Vector3.up * WheelRadius;
            dot.color = new Color(1f, 1f, 1f, (i + 1f) / WheelDots);
            dot.raycastTarget = false;
        }
        return wheel;
    }
}
