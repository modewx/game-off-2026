using UnityEngine;

public abstract class IdentifiedAsset : ScriptableObject
{
    [SerializeField] private string id;
    public string Id => id;

#if UNITY_EDITOR
    public void StampId(string guid)
    {
        if (id == guid) return;
        id = guid;
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
    }
#endif
}