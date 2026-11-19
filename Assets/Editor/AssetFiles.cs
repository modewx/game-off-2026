using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class AssetFiles
{
    // Saves a new asset in the folder, named after the text with characters a file name can't have replaced.
    internal static void Create(Object asset, string folder, string name)
    {
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(folder), Path.GetFileName(folder));
        string fileName = string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileName}.asset"));
    }

    internal static T Find<T>(System.Func<T, bool> match) where T : Object =>
        AssetDatabase.FindAssets($"t:{typeof(T).Name}")
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
            .FirstOrDefault(asset => asset != null && match(asset));
}
