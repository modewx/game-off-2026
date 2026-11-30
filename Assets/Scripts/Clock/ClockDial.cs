using TMPro;
using UnityEngine;

[ExecuteAlways]
public class ClockDial : MonoBehaviour
{
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int HoursId = Shader.PropertyToID("_Hours");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");

    [SerializeField] ClockFace face;
    [SerializeField] TMP_Text hour;

    private float seed;
    private float lastProgress;

    public Material Material => face != null ? face.Source : null;

    void OnEnable() => seed = Random.value * 100f;

    void Update()
    {
        AdvancingClock clock = AdvancingClock.Instance;
        if (clock == null || face == null || face.Rendered == null) return;

        float progress = clock.DayProgress;
        if (progress <= 0f && lastProgress > 0f) seed = Random.value * 100f;
        lastProgress = progress;

        Material material = face.Rendered;
        material.CopyPropertiesFromMaterial(face.Source);
        material.SetFloat(ProgressId, progress);
        material.SetFloat(HoursId, clock.EndHour - clock.StartHour);
        material.SetFloat(SeedId, seed);

        if (hour == null) return;
        int h = clock.Hour == AdvancingClock.DayOver ? clock.EndHour : clock.Hour;
        hour.text = $"{(h % 12 == 0 ? 12 : h % 12)} {(h % 24 < 12 ? "AM" : "PM")}";
    }
}
