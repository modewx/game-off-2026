using UnityEngine;

// Shows the field in the Inspector only while the enum or int field next to it has this value,
// e.g. [ShowIf(nameof(type), BubbleType.Journal)].
public class ShowIfAttribute : PropertyAttribute
{
    public readonly string field;
    public readonly int value;

    public ShowIfAttribute(string field, object value)
    {
        this.field = field;
        this.value = System.Convert.ToInt32(value);
    }
}
