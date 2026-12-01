using UnityEngine;
using UnityEngine.UI;

public class ScreenFade : MonoBehaviour
{
    private static ScreenFade instance;

    private CanvasGroup group;
    private float target;
    private float seconds;
    private float wait;

    public static float Alpha => instance != null ? instance.group.alpha : 0f;

    public static void To(float alpha, float seconds = 0f, float wait = 0f)
    {
        if (instance == null) instance = ScreenFade.Create();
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
        return fade;
    }
}
