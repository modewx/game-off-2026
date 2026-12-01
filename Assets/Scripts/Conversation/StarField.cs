using UnityEngine;
using UnityEngine.UI;

public class StarField : MonoBehaviour
{
    [SerializeField] int count = 80;
    [SerializeField] Color color = new(1f, 0.97f, 0.85f);
    [SerializeField] Vector2 size = new(12f, 46f);
    [SerializeField] float twinkleSpeed = 2f;
    [SerializeField] float drift = 0.006f;
    [SerializeField] Vector2 life = new(5f, 12f);
    [SerializeField] float fadeSeconds = 1.5f;

    private Image[] stars;
    private Vector2[] seeds;
    private Vector2[] places;
    private Vector2[] ways;
    private float[] born;
    private float[] lives;
    private float dyingSince = -1f;
    private float dyingSeconds;

    void Awake()
    {
        var shape = Shape(64);
        stars = new Image[count];
        seeds = new Vector2[count];
        places = new Vector2[count];
        ways = new Vector2[count];
        born = new float[count];
        lives = new float[count];
        for (int i = 0; i < count; i++)
        {
            var star = new GameObject("Star", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            star.transform.SetParent(transform, false);
            star.sprite = shape;
            star.raycastTarget = false;
            stars[i] = star;
            Spawn(i);
            born[i] -= Random.value * lives[i];
        }
    }

    public void Die(float seconds)
    {
        dyingSince = Time.unscaledTime;
        dyingSeconds = seconds;
    }

    void Update()
    {
        float t = Time.unscaledTime;
        for (int i = 0; i < stars.Length; i++)
        {
            if (t - born[i] > lives[i] && dyingSince < 0f) Spawn(i);
            places[i] += ways[i] * (drift * Time.unscaledDeltaTime);
            places[i] = new Vector2(Wrap(places[i].x), Wrap(places[i].y));
            stars[i].rectTransform.anchorMin = stars[i].rectTransform.anchorMax = places[i];
            float twinkle = 0.5f + 0.5f * Mathf.Sin(t * twinkleSpeed * (0.6f + seeds[i].x) + seeds[i].y * 40f);
            stars[i].color = new Color(color.r, color.g, color.b, color.a * (0.3f + 0.7f * twinkle) * Alive(i, t));
        }
    }

    private void Spawn(int i)
    {
        seeds[i] = new Vector2(Random.value, Random.value);
        places[i] = new Vector2(Random.value, Random.value);
        ways[i] = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1f);
        born[i] = Time.unscaledTime;
        lives[i] = Random.Range(life.x, life.y);
        stars[i].rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(size.x, size.y, seeds[i].x * seeds[i].x);
    }

    private float Alive(int i, float t)
    {
        float age = t - born[i];
        float alive = Mathf.Clamp01(age / fadeSeconds) * Mathf.Clamp01((lives[i] - age) / fadeSeconds);
        if (dyingSince < 0f) return alive;
        return alive * (1f - Mathf.Clamp01((t - dyingSince) / (dyingSeconds * Mathf.Lerp(0.4f, 1f, seeds[i].y))));
    }

    private static float Wrap(float place) => Mathf.Repeat(place + 0.03f, 1.06f) - 0.03f;

    private static UnityEngine.Sprite Shape(int pixels)
    {
        var texture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < pixels; y++)
        {
            for (int x = 0; x < pixels; x++)
            {
                var q = new Vector2(Mathf.Abs((x + 0.5f) / pixels * 2f - 1f), Mathf.Abs((y + 0.5f) / pixels * 2f - 1f));
                float light = Mathf.Clamp01(1f - q.magnitude / 0.45f)
                    + Mathf.Clamp01(1f - q.x / 0.18f) * Mathf.Clamp01(1f - q.y)
                    + Mathf.Clamp01(1f - q.y / 0.18f) * Mathf.Clamp01(1f - q.x);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(light)));
            }
        }
        texture.Apply();
        return UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, pixels, pixels), Vector2.one * 0.5f);
    }
}
