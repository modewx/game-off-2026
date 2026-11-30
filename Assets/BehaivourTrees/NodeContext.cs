using System;
using System.Collections.Generic;
using Unity.Behavior;
using Action = Unity.Behavior.Action;

public static class NodeContext
{
    // A node saved before one of its fields existed, or whose field was never set, loads that field as null.
    public static T ValueOrDefault<T>(this BlackboardVariable<T> variable, T fallback = default) =>
        variable != null ? variable.Value : fallback;

    // The id of the storyline a field names, or empty when it names none.
    public static string StorylineId(this BlackboardVariable<StorylineAsset> field)
    {
        StorylineAsset storyline = field.ValueOrDefault();
        return storyline != null ? storyline.Id : string.Empty;
    }

    // The nearest node of type T above this one, e.g. the Schedule Entry an action sits under.
    public static T FindAbove<T>(Node node) where T : Node
    {
        for (Node current = ParentOf(node); current != null; current = ParentOf(current))
        {
            if (current is T match) return match;
        }
        return null;
    }

    public static List<T> AllAbove<T>(Node node) where T : Node
    {
        var found = new List<T>();
        for (Node current = ParentOf(node); current != null; current = ParentOf(current))
        {
            if (current is T match) found.Add(match);
        }
        return found;
    }

    // The conditions of the When nodes above a node, except those between a Schedule Entry and its Conversation
    // Interaction: they're the interaction's requirement, checked when the player is offered it.
    public static List<StateCondition> ConditionsAbove(Node node)
    {
        var found = new List<StateCondition>();
        bool requirement = false;
        for (Node current = ParentOf(node); current != null; current = ParentOf(current))
        {
            if (current is ConversationInteractionModifier) requirement = true;
            else if (current is ScheduleEntryModifier) requirement = false;
            else if (current is ConditionModifier condition && !requirement) found.Add(condition.Condition);
        }
        return found;
    }

    // The When nodes between a Conversation Interaction and its Schedule Entry.
    public static List<StateCondition> RequirementsOf(ConversationInteractionModifier interaction)
    {
        var found = new List<StateCondition>();
        for (Node current = ParentOf(interaction); current != null && current is not ScheduleEntryModifier; current = ParentOf(current))
        {
            if (current is ConditionModifier condition) found.Add(condition.Condition);
        }
        return found;
    }

    public static List<ConditionModifier> WhensBetween(Node node, Node above)
    {
        var found = new List<ConditionModifier>();
        for (Node current = ParentOf(node); current != null && current != above; current = ParentOf(current))
        {
            if (current is ConditionModifier condition) found.Add(condition);
        }
        return found;
    }

    // the Waits between a node and the nearest stopAt above it (or the top): their seconds, and if one asks for the missed storyline
    public static (float seconds, bool misses) WaitAbove(Node node, params Type[] stopAt)
    {
        float seconds = 0f;
        bool misses = false;
        for (Node current = ParentOf(node); current != null && !Array.Exists(stopAt, type => type.IsInstanceOfType(current)); current = ParentOf(current))
        {
            if (current is not WaitModifier wait) continue;
            seconds += Math.Max(0f, wait.Seconds.ValueOrDefault());
            misses |= wait.IfWaitingWhenHourChangesSetMissedStoryline.ValueOrDefault();
        }
        return (seconds, misses);
    }

    // Calls give on every T below `from`. Stops at nested nodes of from's own type: they hand down their own.
    public static void HandDown<T>(Node from, Action<T> give) where T : class
    {
        foreach (Node child in ChildrenOf(from)) HandDown(child, from.GetType(), give);
    }

    private static void HandDown<T>(Node node, Type stopAt, Action<T> give) where T : class
    {
        if (node == null || node.GetType() == stopAt) return;
        if (node is T user) give(user);
        foreach (Node child in ChildrenOf(node)) HandDown(child, stopAt, give);
    }

    private static Node ParentOf(Node node) => node switch
    {
        Action action => action.Parent,
        Modifier modifier => modifier.Parent,
        Composite composite => composite.Parent,
        Join join => join.Parents.Count > 0 ? join.Parents[0] : null, // a join has several parents; this follows the first
        _ => null,
    };

    private static IEnumerable<Node> ChildrenOf(Node node) => node switch
    {
        Composite composite => composite.Children,
        Modifier modifier => new[] { modifier.Child },
        Join join => new[] { join.Child },
        _ => Array.Empty<Node>(),
    };
}
