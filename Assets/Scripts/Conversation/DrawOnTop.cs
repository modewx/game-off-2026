using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// For what floats in the level, like speech bubbles: seen through walls, columns and characters.
public static class DrawOnTop
{
    private const int SortingOrder = 100;
    private static readonly int ZTestMode = Shader.PropertyToID("unity_GUIZTestMode");
    private static readonly Dictionary<Material, Material> copies = new();

    // Statics survive between plays when the editor skips domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => copies.Clear();

    public static void Apply(GameObject root)
    {
        if (root.TryGetComponent(out Canvas canvas)) canvas.sortingOrder += SortingOrder;
        if (root.TryGetComponent(out Renderer renderer)) renderer.sortingOrder += SortingOrder;
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true)) text.fontSharedMaterial = Of(text.fontSharedMaterial);
        foreach (var image in root.GetComponentsInChildren<Image>(true)) image.material = Of(image.material);
    }

    public static Material Of(Material source)
    {
        if (copies.TryGetValue(source, out var copy)) return copy;
        copy = new Material(source) { name = source.name + " (On Top)" };
        copy.SetInt(ZTestMode, (int)CompareFunction.Always);
        return copies[source] = copy;
    }
}
