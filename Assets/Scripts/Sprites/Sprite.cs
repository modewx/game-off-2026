using UnityEngine;


// Run Start and Update in Edit mode to get the sprite to show.
[ExecuteAlways]
public class Sprite : MonoBehaviour
{
    [SerializeField] private float worldHeight;
    private float worldWidth = 0.0f;
    private float aspectRatio = 1.0f;
    private Mesh mesh;
    public SpriteSpecs specs;
    public SpriteSpec spec;

    // Update the mesh after there have been changes to the properties of the component. 
    void OnValidate()
    {
      Init();
    }

    // Update the mesh on Start to set it up when the game boots up.
    void Start()
    {
      Init();
      SetSpriteSheet(specs.Get(SpriteId.JESTER));
    }

    public void SetSpriteSheet(SpriteSpec spec)
    { 
      this.spec = spec;
      var material = GetComponent<MeshRenderer>().sharedMaterial;
      material.SetFloat("_Cols", spec.cols);
      material.SetFloat("_Rows", spec.rows);
      material.SetFloat("_FrameIndex", 0);
      material.SetTexture("_Sprite", spec.sprite);
    }

    private void Init()
    {
      specs = GameObject.Find("SpriteSpecs").GetComponent<SpriteSpecs>();
      // Resize plane to match the aspect ratio of the sprite and scale to the desired world
      // height.
      aspectRatio = spec.frameWidth / spec.frameHeight;
      worldWidth = worldHeight * aspectRatio;

      var halfH = worldHeight / 2f;
      var halfW = worldWidth / 2f;

      mesh = new Mesh();
      GetComponent<MeshFilter>().sharedMesh = mesh;
      mesh.vertices = new Vector3[]
      {
        new Vector3(-halfW, -halfH, 0f),
        new Vector3(halfW, -halfH, 0f),
        new Vector3(-halfW, halfH, 0f),
        new Vector3(halfW, halfH, 0f),
      };
      mesh.triangles = new int[]{0, 2, 1, 1, 2, 3};
      mesh.uv = new Vector2[]
      {
        new Vector2(0f, 0f),
        new Vector2(1f, 0f),
        new Vector2(0f, 1f),
        new Vector2(1f, 1f),
      };
      mesh.RecalculateNormals();
  }

  private void OnDestroy()
  {
    if (mesh)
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
