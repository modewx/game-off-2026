using UnityEngine;

public static class ProceduralSprites
{
    private static UnityEngine.Sprite square;
    private static UnityEngine.Sprite disc;
    private static UnityEngine.Sprite bubble;
    private static UnityEngine.Sprite panel;
    private static UnityEngine.Sprite outline;
    private static UnityEngine.Sprite smoke;

    public static UnityEngine.Sprite Square
    {
        get
        {
            if (square != null) return square;
            Texture2D white = Texture2D.whiteTexture;
            return square = UnityEngine.Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), Vector2.one * 0.5f, white.width);
        }
    }

    public static UnityEngine.Sprite Disc => disc != null ? disc : disc = Circle((r, p) => Mathf.Clamp01((1f - r) * 16f));

    public static UnityEngine.Sprite Bubble => bubble != null ? bubble : bubble = Circle((r, p) =>
    {
        float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.85f) / 0.12f);
        float fill = r < 0.85f ? 0.25f : 0f;
        float shine = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(-0.35f, 0.35f)) / 0.2f);
        return Mathf.Max(ring, fill, shine);
    });

    public static UnityEngine.Sprite Smoke => smoke != null ? smoke : smoke = CreateSmoke();

    public static UnityEngine.Sprite Panel => panel != null ? panel : panel = Rounded(d => Mathf.Clamp01(0.5f - d));

    public static UnityEngine.Sprite Outline => outline != null ? outline : outline = Rounded(d => Mathf.Clamp01(2f - Mathf.Abs(d + 2f)));

    public static Transform Shape(Transform parent, UnityEngine.Sprite sprite, Color color, Vector2 size, Vector2 position, float angle, int order)
    {
        var part = new GameObject("Shape", typeof(SpriteRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        part.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = part.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        return part.transform;
    }

    private static UnityEngine.Sprite Rounded(System.Func<float, float> alphaAt)
    {
        const int size = 64;
        const float radius = 20f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        Vector2 inner = Vector2.one * (size * 0.5f - radius);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 p = new Vector2(Mathf.Abs(x + 0.5f - size * 0.5f), Mathf.Abs(y + 0.5f - size * 0.5f)) - inner;
            float distance = Vector2.Max(p, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(p.x, p.y), 0f) - radius;
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alphaAt(distance) * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * (radius + 4f));
    }

    private static UnityEngine.Sprite CreateSmoke()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
            float noise = 0.6f * Mathf.PerlinNoise(p.x * 2.2f + 3.1f, p.y * 2.2f + 7.4f) + 0.4f * Mathf.PerlinNoise(p.x * 5.5f + 11.3f, p.y * 5.5f + 2.6f);
            float alpha = Mathf.SmoothStep(0f, 1f, (0.7f - p.magnitude + (noise - 0.5f) * 0.6f) * 2.5f);
            float light = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(0.55f + (p.y - p.x) * 0.4f + (noise - 0.5f) * 1.1f));
            byte shade = (byte)(light * 255f);
            pixels[y * size + x] = new Color32(shade, shade, shade, (byte)(alpha * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size * 0.75f);
    }

    private static UnityEngine.Sprite Circle(System.Func<float, Vector2, float> alphaAt)
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alphaAt(p.magnitude, p)) * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }
}
