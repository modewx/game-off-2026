using UnityEngine;
using UnityEngine.UI;

// a color over the whole screen, the hud and the song menu too. made the first time it's set
public class ScreenFade : MonoBehaviour
{
    private static ScreenFade s_Instance;
    private Image m_Image;

    private static ScreenFade Instance => s_Instance != null ? s_Instance : s_Instance = Create();

    // alpha 0: clear, 1: covered
    public static void Set(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        Instance.m_Image.color = color;
        Instance.m_Image.enabled = color.a > 0f;
    }

    private static ScreenFade Create()
    {
        var host = new GameObject("Screen Fade", typeof(RectTransform), typeof(Canvas));
        var canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // over every other canvas: the song menu is 100, the coherence hud 102

        var image = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(host.transform, false);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
        image.raycastTarget = false;
        image.enabled = false;

        var fade = host.AddComponent<ScreenFade>();
        fade.m_Image = image;
        return fade;
    }
}
