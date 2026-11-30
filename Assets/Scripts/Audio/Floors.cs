using UnityEngine;

// a floor is a trigger collider on a "Floor <label>" layer, the label being its FMOD Floor Type: Floor Carpet plays Carpet
public static class Floors
{
    public const string Parameter = "Floor Type";

    private const string Prefix = "Floor ";
    private const float FeetRadius = 0.25f;
    private static readonly Collider[] s_Hits = new Collider[4];
    private static int s_Mask = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => s_Mask = -1;

    // null off every floor, so the event keeps its default
    public static string At(Vector3 feet)
    {
        int count = Physics.OverlapSphereNonAlloc(feet, FeetRadius, s_Hits, Mask, QueryTriggerInteraction.Collide);
        return count > 0 ? LayerMask.LayerToName(s_Hits[0].gameObject.layer).Substring(Prefix.Length) : null;
    }

    private static int Mask => s_Mask >= 0 ? s_Mask : s_Mask = FloorLayers();

    private static int FloorLayers()
    {
        int mask = 0;
        for (int layer = 0; layer < 32; layer++)
            if (LayerMask.LayerToName(layer).StartsWith(Prefix)) mask |= 1 << layer;
        return mask;
    }
}
