using System;

// A When-like node: its condition is added to the rules and effects below it.
[Serializable]
public abstract class ConditionModifier : PassThroughModifier
{
    public abstract StateCondition Condition { get; }
}
