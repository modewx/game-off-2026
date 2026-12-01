using System.Collections.Generic;
using UnityEngine;

// a character's fade, written by ClipZone; applied to all its sprites, inactive animation frames included
public class Clippable : MonoBehaviour
{
    private static readonly int ClipId = Shader.PropertyToID("_Clip");

    public float clip;

    [Tooltip("Sprites listed in ClipMaterials, found at start (inactive frames included). Empty means nothing can fade.")]
    [SerializeField] List<Renderer> renderers = new List<Renderer>();

    private MaterialPropertyBlock block;
    // created on first use: a recompile during play mode resets fields without running Awake again
    private MaterialPropertyBlock Block => block ??= new MaterialPropertyBlock();
    private float applied;
    private bool reported;

    void Awake()
    {
        GetComponentsInChildren(true, renderers);
        renderers.RemoveAll(r => !ClipMaterials.Fadeable(r));
        if (renderers.Count == 0) Debug.LogWarning($"[Clip] {name} has no sprite listed in ClipMaterials", this);
    }

    // rewritten every frame while faded, in case something else resets the sprites' property blocks
    void LateUpdate()
    {
        if (clip <= 0f && applied <= 0f) return;
        bool swap = (clip > 0f) != (applied > 0f);
        foreach (var r in renderers)
        {
            if (r == null) continue;
            if (swap) ClipMaterials.Use(r, clip > 0f);
            r.GetPropertyBlock(Block);
            if (!reported && applied > 0f && r.gameObject.activeInHierarchy && !Mathf.Approximately(Block.GetFloat(ClipId), applied))
            {
                reported = true;
                Debug.LogWarning($"[Clip] {name}: {r.name} lost _Clip ({Block.GetFloat(ClipId):0.00} instead of {applied:0.00})", this);
            }
            Block.SetFloat(ClipId, clip);
            r.SetPropertyBlock(Block);
        }
        if ((int)(clip * 4f) != (int)(applied * 4f)) Debug.Log($"[Clip] {name} clip {clip:0.00} on {renderers.Count} sprites");
        applied = clip;
    }
}
