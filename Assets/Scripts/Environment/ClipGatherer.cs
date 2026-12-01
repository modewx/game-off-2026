using System.Collections.Generic;
using UnityEngine;

// trigger box that feeds its ClipZone: static geo inside it at start, Clippable npcs (kinematic rigidbody on their trigger) while inside
[RequireComponent(typeof(BoxCollider))]
public class ClipGatherer : MonoBehaviour
{
    private static readonly int ClipId = Shader.PropertyToID("_Clip");

    [Tooltip("Zone to feed. Leave empty to use the ClipZone on a parent.")]
    [SerializeField] ClipZone zone;

    private readonly HashSet<Renderer> gathered = new HashSet<Renderer>();
    private readonly HashSet<Clippable> npcs = new HashSet<Clippable>();
    private readonly List<Renderer> found = new List<Renderer>();
    private BoxCollider box;

    void Awake()
    {
        if (zone == null) zone = GetComponentInParent<ClipZone>();
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    // static geo never fires trigger events (no rigidbody on either side), so it is gathered once here
    void Start()
    {
        var t = transform;
        var extents = Vector3.Scale(box.size * 0.5f, t.lossyScale);
        foreach (var c in Physics.OverlapBox(t.TransformPoint(box.center), extents, t.rotation, ~0, QueryTriggerInteraction.Ignore))
            OnTriggerEnter(c);
    }

    void OnTriggerEnter(Collider other)
    {
        if (Skip(other)) return;
        var npc = other.GetComponentInParent<Clippable>();
        if (npc != null) { if (zone.Add(npc)) npcs.Add(npc); return; }
        foreach (var r in RenderersOf(other))
            if (zone.Add(r)) gathered.Add(r);
    }

    void OnTriggerExit(Collider other)
    {
        if (Skip(other)) return;
        var npc = other.GetComponentInParent<Clippable>();
        if (npc != null) { if (npcs.Remove(npc)) zone.Remove(npc); return; }
        foreach (var r in RenderersOf(other))
            if (gathered.Remove(r)) zone.Remove(r);
    }

    void OnDisable()
    {
        if (zone == null) return;
        foreach (var r in gathered) zone.Remove(r);
        foreach (var n in npcs) zone.Remove(n);
        gathered.Clear();
        npcs.Clear();
    }

    bool Skip(Collider other) => zone == null || other.GetComponent<ClipZone>() != null || other.GetComponent<ClipGatherer>() != null
        || other.GetComponentInParent<InputMover>() != null;

    // geo: renderers under the collider whose material has _Clip
    List<Renderer> RenderersOf(Collider other)
    {
        other.GetComponentsInChildren(true, found);
        found.RemoveAll(r => r.sharedMaterial == null || !r.sharedMaterial.HasProperty(ClipId));
        return found;
    }
}
