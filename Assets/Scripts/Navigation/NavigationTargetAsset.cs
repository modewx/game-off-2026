using UnityEngine;
using UnityEngine.SceneManagement;

// Points at a scene object with a NavigationTarget by its name, so graphs can use it without a scene reference.
// Tools > Rules > Create Navigation Target Assets From Open Scenes makes one per NavigationTarget.
[CreateAssetMenu(menuName = "Navigation/Navigation Target")]
public class NavigationTargetAsset : ScriptableObject
{
    // The scene object's name. Empty: the asset's own name.
    [SerializeField] private string id;
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id.Trim();

    // Prefers a match in the given scene when several loaded scenes have one with this name.
    public bool TryFind(Scene preferred, out GameObject target)
    {
        target = null;
        foreach (NavigationTarget candidate in FindObjectsByType<NavigationTarget>(FindObjectsInactive.Include))
        {
            if (candidate.name != Id) continue;
            target = candidate.gameObject;
            if (target.scene == preferred) return true;
        }
        return target != null;
    }

#if UNITY_EDITOR
    public void SetId(string value) => id = value;
#endif
}
