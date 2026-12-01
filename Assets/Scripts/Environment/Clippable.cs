using System.Collections.Generic;
using UnityEngine;

// a character's fade, written by ClipZone; applied to all its sprites, inactive animation frames included
public class Clippable : MonoBehaviour
{
    private static readonly int ClipId = Shader.PropertyToID("_Clip");

    public float clip;

    [Tooltip("Sprites with a _Clip material, found at start (inactive frames included). Empty means nothing can fade.")]
    [SerializeField] List<Renderer> renderers = new List<Renderer>();
    private MaterialPropertyBlock block;
    private float applied;
    private bool reported;

    void Awake()
    {
        GetComponentsInChildren(true, renderers);
        renderers.RemoveAll(r => r.sharedMaterial == null || !r.sharedMaterial.HasProperty(ClipId));
        if (renderers.Count == 0) Debug.LogWarning($"[Clip] {name} has no sprite with a _Clip material", this);
        block = new MaterialPropertyBlock();
    }

    // rewritten every frame while faded, in case something else resets the sprites' property blocks
    void LateUpdate()
    {
        if (clip <= 0f && applied <= 0f) return;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            if (!reported && applied > 0f && r.gameObject.activeInHierarchy && !Mathf.Approximately(block.GetFloat(ClipId), applied))
            {
                reported = true;
                Debug.LogWarning($"[Clip] {name}: {r.name} lost _Clip ({block.GetFloat(ClipId):0.00} instead of {applied:0.00})", this);
            }
            block.SetFloat(ClipId, clip);
            r.SetPropertyBlock(block);
        }
        if ((int)(clip * 4f) != (int)(applied * 4f)) Debug.Log($"[Clip] {name} clip {clip:0.00} on {renderers.Count} sprites");
        applied = clip;
    }
}
