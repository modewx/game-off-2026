using System.Linq;
using UnityEditor;
using UnityEngine;

// Makes a NavigationTargetAsset for every NavigationTarget in the open scenes, named after the scene object.
internal static class NavigationTargetAssets
{
    private const string k_Folder = "Assets/Data/NavigationTargets";

    [MenuItem("Tools/Rules/Create Navigation Target Assets From Open Scenes")]
    private static void CreateFromOpenScenes()
    {
        string[] names = Object.FindObjectsByType<NavigationTarget>(FindObjectsInactive.Include)
            .Select(target => target.name).Distinct().ToArray();
        int created = names.Count(id => Find(id) == null && Create(id) != null);
        AssetDatabase.SaveAssets();
        Debug.Log($"Navigation targets: {names.Length} in the open scenes, {created} new assets in {k_Folder}.");
    }

    internal static NavigationTargetAsset FindOrCreate(string id) => Find(id) ?? Create(id);

    private static NavigationTargetAsset Find(string id) =>
        AssetDatabase.FindAssets($"t:{nameof(NavigationTargetAsset)}")
            .Select(guid => AssetDatabase.LoadAssetAtPath<NavigationTargetAsset>(AssetDatabase.GUIDToAssetPath(guid)))
            .FirstOrDefault(asset => asset != null && asset.Id == id);

    private static NavigationTargetAsset Create(string id)
    {
        if (!AssetDatabase.IsValidFolder(k_Folder)) AssetDatabase.CreateFolder("Assets/Data", "NavigationTargets");
        var asset = ScriptableObject.CreateInstance<NavigationTargetAsset>();
        asset.SetId(id);
        AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{k_Folder}/{id}.asset"));
        return asset;
    }
}
