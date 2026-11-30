using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CullCandidate
{
    public GameObject obj;
    public Vector3[] vertices = new Vector3[8];
    public Vector3 center;
    public Vector3 extents;
    public Renderer renderer;
    public bool correct = false;
    // Result of the last culling test, used for gizmo debugging.
    public bool culled = false;

    public CullCandidate(GameObject obj)
    {
        this.obj = obj;
        renderer = this.obj.GetComponent<Renderer>();
    }

    public bool UpdateBounds()
    {
        MeshFilter meshFilter;
        obj.TryGetComponent<MeshFilter>(out meshFilter);
        if (meshFilter == null || meshFilter.sharedMesh == null) return false;

        var mesh = meshFilter.sharedMesh;
        Bounds localBounds = mesh.bounds;
        center = localBounds.center;
        extents = localBounds.extents;
        // Left, bottom, back.
        vertices[0] = center + new Vector3(-extents.x, -extents.y, -extents.z);
        // Left, bottom, front.
        vertices[1] = center + new Vector3(-extents.x, -extents.y, extents.z);
        // Left, top, back.
        vertices[2] = center + new Vector3(-extents.x, extents.y, -extents.z);
        // Left, top, front.
        vertices[3] = center + new Vector3(-extents.x, extents.y, extents.z);
        // Right, bottom, back.
        vertices[4] = center + new Vector3(extents.x, -extents.y, -extents.z);
        // Right, bottom, front.
        vertices[5] = center + new Vector3(extents.x, -extents.y, extents.z);
        // Right, top, back.
        vertices[6] = center + new Vector3(extents.x, extents.y, -extents.z);
        // Right, top, front.
        vertices[7] = center + new Vector3(extents.x, extents.y, extents.z);

        var transform = obj.GetComponent<Transform>();
        for (int i = 0; i < 8; i++)
        {
            vertices[i] = transform.TransformPoint(vertices[i]);
        }
        correct = true;
        return true;
    }
}

// Trigger callbacks require the collider to be a trigger and at least one of the two
// objects to have a Rigidbody. A kinematic one lets the box follow the camera without physics.
[RequireComponent(typeof(BoxCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Culling : MonoBehaviour
{
    public float zOffset = 0f;
    public float zLength = 10f;
    // The 2nd z near plane, + values are in front and - values are behind the
    // camera.
    public float z2ndNear = 0f;
    public Camera camera;
    public BoxCollider collider;
    private Dictionary<GameObject, CullCandidate> candidatesToCull =
        new Dictionary<GameObject, CullCandidate>();
    private Vector3 size = new Vector3();
    private Vector3 center = new Vector3();
    public GameObject debugObj;
    private CullCandidate debugCand;
    private Vector3[] cameraSpaceVertices = new Vector3[8];
    public bool enableBoundedOveralpTest = false;

    private static readonly int[,] Edges =
    {
        {0,1},{2,3},{4,5},{6,7},   // Along Z.
        {0,2},{1,3},{4,6},{5,7},   // Along Y.
        {0,4},{1,5},{2,6},{3,7},   // Along X.
    };

#if UNITY_EDITOR
    public void OnValidate()
    {
        UpdateBox();
        if (debugObj)
        {
            debugCand = candidatesToCull.GetValueOrDefault(debugObj, null);
        }
    }
#endif

    void Start()
    {
        camera = transform.parent.gameObject.GetComponent<Camera>();
        collider = GetComponent<BoxCollider>();
        collider.isTrigger = true;

        if (!TryGetComponent(out Rigidbody body)) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        UpdateBox();
    }

    void UpdateBox()
    {
        float height = camera.orthographicSize * 2f;
        size.Set(camera.aspect * height, height, zLength);
        collider.size = size;
        // The box starts at the location of the camera growing |zLength| in the opposite direction
        // of its forward vector.
        center.Set(0f, 0f, -zLength / 2f - zOffset);
        collider.center = center;
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"enter cand: {other.gameObject.name}");
        CullCandidate candidate = new CullCandidate(other.gameObject);
        // Only track the object if it was possible to generate bounds for it.
        if (candidate.UpdateBounds())
        {
            candidatesToCull.TryAdd(other.gameObject, candidate);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Debug.Log($"exit cand: {other.gameObject.name}");
        candidatesToCull.Remove(other.gameObject);
        var renderer = other.GetComponent<Renderer>();
        renderer.enabled = true;
        renderer.material.color = Color.white;
    }

    void Update()
    {
        var camComp = camera.GetComponent<Camera>();
        var camTransform = camera.GetComponent<Transform>();
        var camForward = camTransform.forward;
        var camPos = camTransform.position;

        foreach (var pair in candidatesToCull)
        {
            var candToCull = pair.Value;
            var behindCamera = candToCull.vertices.Any((vertex) => {
                var vertexFromCamera = vertex - camPos;
                float dot = Vector3.Dot(camForward, vertexFromCamera);
                return dot <= z2ndNear;
            });
            bool culled = behindCamera;
            if (enableBoundedOveralpTest)
            {
                culled = culled && IntersectsZ2ndNear(
                    candToCull, camTransform, size.x / 2f, size.y / 2f);
            }
            candToCull.culled = culled;
            candToCull.renderer.enabled = !culled;
            // candToCull.renderer.material.color = culled ? Color.green : Color.white;
        }
    }

    bool IntersectsZ2ndNear(CullCandidate cand,
                            Transform camTransform,
                            float halfW,
                            float halfH)
    {
        // Transform the vertices to camera space.
        for (int i = 0; i < cand.vertices.Length; i++)
        {
            cameraSpaceVertices[i] =
                camTransform.InverseTransformPoint(cand.vertices[i]);
        }
        
        bool atLeastOnePointCrosses = false;
        float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
        for (int i = 0; i < Edges.GetLength(0); i++)
        {
            // Obtain the 2 points of each edge/segment.
            Vector3 a = cameraSpaceVertices[Edges[i, 0]];
            Vector3 b = cameraSpaceVertices[Edges[i, 1]];
            // Find the distance to the z near plane along the z axis. The edge
            // crosses the Z plane if the distances have different signs.
            var dAToZ = a.z - z2ndNear;
            var dBToZ = b.z - z2ndNear;
            if (Math.Sign(dAToZ) * Math.Sign(dBToZ) >= 0) continue;
            var AtoZRatio = dAToZ / (dAToZ - dBToZ);
            Vector3 aToB = b - a;
            Vector3 pAtZ = a + (aToB * AtoZRatio);
            // Obtain the bounds of the sliced polygon.
            minX = Math.Min(minX, pAtZ.x);
            minY = Math.Min(minY, pAtZ.y);
            maxX = Math.Max(maxX, pAtZ.x);
            maxY = Math.Max(maxY, pAtZ.y);
            atLeastOnePointCrosses = true;
        }
        if (!atLeastOnePointCrosses) return false;
        var overlapsX = !(maxX < -halfW || halfW < minX);
        var overlapsY = !(maxY < -halfH || halfH < minY);
        return overlapsX && overlapsY;
    }
    void OnDrawGizmosSelected()
    {
        if (collider == null) return;
        if (debugCand != null && debugCand.correct)
        {
            Gizmos.matrix = debugCand.obj.GetComponent<Transform>().localToWorldMatrix;
            Gizmos.color = Color.violet;
            Gizmos.DrawWireCube(debugCand.center, debugCand.extents * 2f);
        }

        // Wireframe of the bounds of every candidate that is being culled. The
        // vertices are already in world space so no matrix is needed.
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.green;
        foreach (var cand in candidatesToCull.Values)
        {
            if (!cand.culled) continue;
            for (int i = 0; i < Edges.GetLength(0); i++)
            {
                Gizmos.DrawLine(cand.vertices[Edges[i, 0]], cand.vertices[Edges[i, 1]]);
            }
        }

        var size = collider.size;
        Gizmos.matrix = GetComponentInParent<Transform>().localToWorldMatrix;
        Gizmos.color = new Color(0f, 0f, 1f, 0.3f);
        Gizmos.DrawCube(new Vector3(0f, 0f, -zLength / 2f - zOffset), size);
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);;
        Gizmos.DrawCube(new Vector3(0f, 0f, z2ndNear), new Vector3(size.x, size.y, 0.001f));
        
    }
}
