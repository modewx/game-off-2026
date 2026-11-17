using UnityEngine;
using UnityEngine.PlayerLoop;


// Run Start and Update in Edit mode to get the sprite to show.
[ExecuteAlways]
public class Sprite : MonoBehaviour
{
    [SerializeField] private float worldHeight = 1f;
    private float worldWidth = 0.0f;
    private float aspectRatio = 1.0f;
    public string id = "";
    private Mesh mesh;
    private SpriteSpecs specs;
    [HideInInspector] public SpriteSpec spec;
    // Keep a vertices array because mesh.vertices is a custom getter that
    // returns a new copy of the array and not a reference so it cannot be
    // modified in place.
    private Vector3[] vertices = new Vector3[4];

#if UNITY_EDITOR
    // Update the mesh after there have been changes to the properties of the component. Note that
    // this code actually runs twice when using the play mode editor because both onValidate and
    // Start run together. It is a nice to be able to change sprites while the game is playing
    // but if it causes trouble it is safe to add `if (Applicate.isPlaying) return;`.
    void OnValidate()
    {
      Init();
    }
#endif

    // Update the mesh on Start to set it up when the game boots up.
    void Start()
    {
      Init();
    }

    public void SetSpriteSheet(string id)
    {
      if (specs == null || id == null || id == "")
      {
        Debug.LogWarning(
            $"Failed to set spritesheet '{id}' on object '{this.gameObject.name}'");
        return;
      }
      this.id = id;
      spec = specs.Get(this.id);

      UpdateMesh();

      var material = GetComponent<MeshRenderer>().sharedMaterial;
      material.SetFloat("_Cols", spec.cols);
      material.SetFloat("_Rows", spec.rows);
      material.SetFloat("_FrameIndex", 0);
      material.SetTexture("_Sprite", spec.sprite);
      material.SetTexture("_SpriteNormal", spec.spriteNormalMap);
    }

    private void Init()
    {
      specs = FindAnyObjectByType<SpriteSpecs>();
      if (specs == null)
      {
        Debug.LogWarning("Failed to find global object with 'SpriteSpecs component in scene.");
        return;
      }
      SetSpriteSheet(id);
#if UNITY_EDITOR
      // Debugging option/hack to clear the mesh of a sprite by setting it to empty string "".
      if (id == "")
      {
        var meshToDestroy = mesh;
        mesh = null;
        GetComponent<MeshFilter>().sharedMesh = null;
        UnityEditor.EditorApplication.delayCall += () =>
        {
          if (meshToDestroy != null)
          {
            DestroyImmediate(meshToDestroy);
          }
        };
      }
#endif
    }

    private void UpdateMesh()
    {
      // Only build the mesh once since they need to be deallocated manually.
      if (mesh == null)
      {
        mesh = new Mesh();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        // Hint Unity that this mesh will update its vertices regularly.
        // TODO: maybe it was better to use transforms? :/
        mesh.MarkDynamic();
        // We set vertices before because triangles and uv validate that they
        // match with the count in the corresponding vertices array.
        mesh.vertices = vertices;
        // Cache as much as possible of the mesh.
        mesh.triangles = new int[]{0, 2, 1, 1, 2, 3};
        mesh.uv = new Vector2[]
        {
          new Vector2(0f, 0f),
          new Vector2(1f, 0f),
          new Vector2(0f, 1f),
          new Vector2(1f, 1f),
        };
      }
      // Resize plane to match the aspect ratio of the sprite and scale to the desired world
      // height.
      aspectRatio = spec.frameWidth / spec.frameHeight;
      worldWidth = worldHeight * aspectRatio;
      var halfH = worldHeight / 2f;
      var halfW = worldWidth / 2f;
      // Just update vertices.
      vertices[0].Set(-halfW, -halfH, 0f);
      vertices[1].Set(halfW, -halfH, 0f);
      vertices[2].Set(-halfW, halfH, 0f);
      vertices[3].Set(halfW, halfH, 0f);
      mesh.vertices = vertices;
      mesh.RecalculateNormals();
      mesh.RecalculateTangents();
  }

  private void OnDestroy()
  {
    DestroyMesh();
  }

  void DestroyMesh()
  {
    if (mesh != null)
    {
      if (Application.isPlaying)
      {
          Destroy(mesh);
      } else
      {
          DestroyImmediate(mesh);
      }
    }
  }
}
