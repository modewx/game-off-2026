using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// A box area that sets the _Clip property (0 = fully visible, 1 = fully clipped) of the
// MAT_blocking shader on a set of renderers while the player is inside it. The value comes
// from a linear gradient between two points: clip is 1 at fullyClippedPoint, 0 at noClipPoint, and it
// fades along the line between them (constant on planes perpendicular to it, past either point
// it stays at that point's value). It is written through a MaterialPropertyBlock so only these
// renderers change, not the shared material.
[RequireComponent(typeof(BoxCollider))]
public class ClipZone : MonoBehaviour
{
    private static readonly int ClipId = Shader.PropertyToID("_Clip");

    [Tooltip("Renderers whose _Clip is driven by this zone. Leave empty to use every renderer under this object.")]
    [SerializeField] List<Renderer> targets = new List<Renderer>();

    [Tooltip("Characters driven by this zone. Filled at runtime by a ClipGatherer while they are inside it.")]
    [SerializeField] List<Clippable> clippables = new List<Clippable>();

    [Tooltip("Where the clip is 1, as an offset from this object's origin in its local space.")]
    [FormerlySerializedAs("fullPoint")]
    [SerializeField] Vector3 fullyClippedPoint = Vector3.zero;

    [Tooltip("Where the clip is 0, as an offset from this object's origin in its local space.")]
    [FormerlySerializedAs("emptyPoint")]
    [SerializeField] Vector3 noClipPoint = new Vector3(0f, 0f, 5f);

    [Tooltip("Max change of the clip value per second, so it animates instead of popping. 0 = instant.")]
    [SerializeField] float speed = 0f;

    private BoxCollider box;
    private Transform player;
    private float current;
    private MaterialPropertyBlock block;
    // created on first use: a recompile during play mode resets fields without running Awake again
    private MaterialPropertyBlock Block => block ??= new MaterialPropertyBlock();

    // Called when the component is added or reset: start with a gradient along the box's Z.
    void Reset()
    {
        var b = GetComponent<BoxCollider>();
        b.isTrigger = true;
        fullyClippedPoint = b.center;
        noClipPoint = b.center + new Vector3(0f, 0f, b.size.z * 0.5f);
    }

    void Awake()
    {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        if (targets.Count == 0) GetComponentsInChildren(targets);
    }

    void Start()
    {
        // The player is the only object driven by input.
        var mover = FindAnyObjectByType<InputMover>();
        if (mover != null) player = mover.transform;
    }

    bool PlayerInside()
    {
        if (player == null || !box.enabled) return false;
        Vector3 p = player.position;
        // ClosestPoint returns the point itself when it is inside the collider.
        return (box.ClosestPoint(p) - p).sqrMagnitude < 0.0001f;
    }

    // Position along the gradient: 1 at fullyClippedPoint, 0 at noClipPoint, clamped outside them.
    float Gradient(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        Vector3 axis = fullyClippedPoint - noClipPoint;
        float lengthSq = axis.sqrMagnitude;
        // Both points are the same, so there is no direction: the whole box is fully clipped.
        if (lengthSq < 1e-8f) return 1f;
        return Mathf.Clamp01(Vector3.Dot(local - noClipPoint, axis) / lengthSq);
    }

    // LateUpdate so the player has already moved this frame.
    void LateUpdate()
    {
        float target = PlayerInside() ? Gradient(player.position) : 0f;
        float next = speed > 0f ? Mathf.MoveTowards(current, target, speed * Time.deltaTime) : target;
        if (Mathf.Approximately(next, current)) return;
        // crossing 0 swaps the renderers between their opaque and fade materials
        bool swap = (next > 0f) != (current > 0f);
        if (swap) Debug.Log($"[Clip] {name} {(next > 0f ? "fading" : "clear")}: {targets.Count} renderers, {clippables.Count} npcs");
        current = next;
        Apply(current, swap);
    }

    void OnDisable()
    {
        current = 0f;
        Apply(0f, true);
    }

    // used by ClipGatherer; returns false when the renderer was already a target
    public bool Add(Renderer r)
    {
        if (r == null || targets.Contains(r)) return false;
        targets.Add(r);
        Apply(r, current, current > 0f);
        return true;
    }

    public void Remove(Renderer r)
    {
        if (targets.Remove(r)) Apply(r, 0f, true);
    }

    // characters keep their own sprites in sync, the zone only writes their value
    public bool Add(Clippable c)
    {
        if (c == null || clippables.Contains(c)) return false;
        Debug.Log($"[Clip] {name} + {c.name} at {current:0.00}");
        clippables.Add(c);
        c.clip = current;
        return true;
    }

    public void Remove(Clippable c)
    {
        if (!clippables.Remove(c) || c == null) return;
        Debug.Log($"[Clip] {name} - {c.name}");
        c.clip = 0f;
    }

    void Apply(float value, bool swap)
    {
        foreach (var r in targets) Apply(r, value, swap);
        foreach (var c in clippables) if (c != null) c.clip = value;
    }

    void Apply(Renderer r, float value, bool swap)
    {
        if (r == null) return;
        if (swap) ClipMaterials.Use(r, value > 0f);
        // Read the block first so other per-renderer overrides are kept.
        r.GetPropertyBlock(Block);
        Block.SetFloat(ClipId, value);
        r.SetPropertyBlock(Block);
    }

    void OnDrawGizmosSelected()
    {
        var b = GetComponent<BoxCollider>();
        if (b == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(b.center, b.size);

        // The line of the gradient and its two ends.
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(fullyClippedPoint, 0.1f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(noClipPoint, 0.1f);
        Gizmos.color = Color.Lerp(Color.yellow, Color.red, 0.5f);
        Gizmos.DrawLine(noClipPoint, fullyClippedPoint);

        // The planes where the clip is 1 (red) and 0 (yellow). Everything on the same
        // plane gets the same value.
        Vector3 axis = fullyClippedPoint - noClipPoint;
        if (axis.sqrMagnitude < 1e-8f) return;
        float planeSize = b.size.magnitude;
        Matrix4x4 local = transform.localToWorldMatrix;
        Quaternion facing = Quaternion.LookRotation(axis);
        Gizmos.matrix = local * Matrix4x4.TRS(fullyClippedPoint, facing, Vector3.one);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(planeSize, planeSize, 0f));
        Gizmos.matrix = local * Matrix4x4.TRS(noClipPoint, facing, Vector3.one);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(planeSize, planeSize, 0f));
        Gizmos.matrix = Matrix4x4.identity;
    }
}
