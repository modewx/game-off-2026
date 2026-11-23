using System.Collections.Generic;
using UnityEngine;

public static class ChildComponentExtensions
{

    public static List<GameObject> GetGameObjectsInImmediateChildren(this GameObject go)
    {
        var results = new List<GameObject>();
        foreach (Transform child in go.transform)
        {
                results.Add(child.gameObject);
        }
        return results;
    }

    public static List<T> GetComponentsInImmediateChildren<T>(this GameObject go) where T : Component
    {
        var results = new List<T>();
        foreach (Transform child in go.transform)
        {
            if (child.TryGetComponent(out T comp))
                results.Add(comp);
        }
        return results;
    }

    public static List<T> GetAllComponentsInImmediateChildren<T>(this GameObject go) where T : Component
    {
        var results = new List<T>();
        var buffer = new List<T>();
        foreach (Transform child in go.transform)
        {
            child.GetComponents(buffer);   // non-allocating overload
            results.AddRange(buffer);
        }
        return results;
    }
}