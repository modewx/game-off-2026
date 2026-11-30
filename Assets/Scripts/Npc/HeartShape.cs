using UnityEngine;

public static class HeartShape
{
    public const float Angle = 45f;

    public static readonly (Vector2 size, Vector2 position)[] Parts =
    {
        (new(0.55f, 0.55f), new(-0.2f, 0.12f)),
        (new(0.55f, 0.55f), new(0.2f, 0.12f)),
        (new(0.68f, 0.68f), new(0f, -0.14f)),
    };

    public static (float flash, float alpha) Pose(Transform fill, Component[] parts, float breakTime, float beatSeconds, float fadeSeconds)
    {
        float swell = Mathf.Sin(Mathf.Clamp01(breakTime / Mathf.Max(0.01f, beatSeconds)) * Mathf.PI);
        float burst = Mathf.Max(0f, breakTime - beatSeconds);
        fill.localPosition = Vector3.right * 0.08f * Mathf.Sin(breakTime * 70f) * swell;
        fill.localScale = Vector3.one * (1f + 0.3f * swell);
        for (int i = 0; i < parts.Length; i++)
        {
            Vector2 home = Parts[i].position;
            Transform part = parts[i].transform;
            part.localPosition = (Vector3)(home + home.normalized * 2.5f * burst) + Vector3.down * 12f * burst * burst;
            part.localRotation = Quaternion.Euler(0f, 0f, Angle - home.x * 1500f * burst);
        }
        return (0.6f * swell, Mathf.Clamp01(1f - burst / Mathf.Max(0.01f, fadeSeconds)));
    }
}
