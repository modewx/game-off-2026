using UnityEngine;

public enum FactType { Bool, Int, Float }

// A fact NPCs can know, picked in When and Set State. Each NPC keeps its own value in its InternalState, under this asset's
// name; the asset only says what kind of value it is and what it is before anything sets it. Values are numbers:
// a Bool is 1 (true) or 0 (false).
[CreateAssetMenu(menuName = "Rules/Fact")]
public class FactAsset : ScriptableObject
{
    [SerializeField] FactType type = FactType.Bool;
    [Tooltip("The value before anything sets it. Bool: 1 true, 0 false.")]
    [SerializeField] float defaultValue;

    public string Id => name;
    public FactType Type => type;
    public float Default => defaultValue;

    public bool Fits(float value) => type switch
    {
        FactType.Bool => value == 0f || value == 1f,
        FactType.Int => value == Mathf.Round(value),
        _ => true,
    };

    public string Format(float value) => type switch
    {
        FactType.Bool => value != 0f ? "true" : "false",
        FactType.Int => Mathf.RoundToInt(value).ToString(),
        _ => value.ToString("0.###"),
    };
}
