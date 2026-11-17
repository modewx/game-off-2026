using Unity.Behavior;
using Action = Unity.Behavior.Action;

public static class NodeContext
{
    // The nearest node of type T above this one, e.g. the Schedule Entry an action sits under.
    public static T FindAbove<T>(Node node) where T : Node
    {
        for (Node current = ParentOf(node); current != null; current = ParentOf(current))
        {
            if (current is T match) return match;
        }
        return null;
    }

    private static Node ParentOf(Node node) => node switch
    {
        Action action => action.Parent,
        Modifier modifier => modifier.Parent,
        Composite composite => composite.Parent,
        Join join => join.Parents.Count > 0 ? join.Parents[0] : null, // a join has several parents; this follows the first
        _ => null,
    };
}