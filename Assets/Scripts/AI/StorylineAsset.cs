using UnityEngine;

// A storyline an NPC can be in. Nodes pick it in a field instead of typing its name, so a typo can't start a new one.
// Create one with Create > Rules > Storyline, or with the + next to a storyline field in a Behavior graph's Inspector.
[CreateAssetMenu(menuName = "Rules/Storyline")]
public class StorylineAsset : ScriptableObject
{
    // The text kept in the NPC's state. Empty: the asset's own name, so renaming the asset renames the storyline.
    [SerializeField] private string id;
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id.Trim();

#if UNITY_EDITOR
    public void SetId(string value) => id = value;
#endif
}
