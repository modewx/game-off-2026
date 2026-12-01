using System.Collections.Generic;
using UnityEngine;

// opaque materials and their fading copies; a renderer only uses the fade one while its clip is above 0,
// so everything else stays opaque and sorts, lights and occludes as before
[CreateAssetMenu(menuName = "Clip Materials")]
public class ClipMaterials : ScriptableObject
{
    [System.Serializable]
    public struct Pair { public Material opaque; public Material fade; }

    [SerializeField] List<Pair> pairs = new List<Pair>();

    private static ClipMaterials instance;
    private static ClipMaterials Instance => instance != null ? instance : instance = Resources.Load<ClipMaterials>("ClipMaterials");

    public static bool Fadeable(Renderer r)
    {
        if (Instance == null) return false;
        foreach (var m in r.sharedMaterials)
            foreach (var p in instance.pairs)
                if (m != null && (m == p.opaque || m == p.fade)) return true;
        return false;
    }

    public static void Use(Renderer r, bool fade)
    {
        if (r == null || Instance == null) return;
        var mats = r.sharedMaterials;
        bool changed = false;
        for (int i = 0; i < mats.Length; i++)
            foreach (var p in instance.pairs)
                if (mats[i] != null && mats[i] == (fade ? p.opaque : p.fade)) { mats[i] = fade ? p.fade : p.opaque; changed = true; break; }
        if (changed) r.sharedMaterials = mats;
    }
}
