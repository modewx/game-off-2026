using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public enum SpriteId
{
  EMPTY,
  TEST_1,
  TEST_2,
}

[Serializable]
public class SpriteSpec
{
  [SerializeField] public int cols;
  [SerializeField] public int rows;
  [SerializeField] public int frameCount;
  [SerializeField] public float fps;
  [SerializeField] public string path;
  public float frameWidth = 0f;
  public float frameHeight = 0f;
  public Texture2D sprite;

  public void LoadSprite()
  {
#if UNITY_EDITOR
    TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
    int originalWidth, originalHeight;
    if (importer == null)
    {
      Debug.LogError("Failed to create importer: " + path);
      return;
    }
    importer.GetSourceTextureWidthAndHeight(out originalWidth, out originalHeight);
    frameWidth = (float)originalWidth / cols;
    frameHeight = (float)originalHeight / rows;
    sprite = AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);
#endif
  }
}

[ExecuteAlways]
public class SpriteSpecs : MonoBehaviour
{
  [SerializeField] private Dictionary<SpriteId, SpriteSpec> specs =
      new Dictionary<SpriteId, SpriteSpec>();

  void Start()
  {
    Init();
  }

  void OnValidate()
  {
    Init();
  }

  void Init()
  {
    foreach (var spec in specs)
    {
      spec.Value.LoadSprite();
    }
  }

  public SpriteSpec Get(SpriteId id)
  {
      return specs[id];
  }
}
