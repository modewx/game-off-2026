using System;
using Unity.Behavior;

[Serializable]
public abstract class PassThroughModifier : Modifier
{
    protected override Status OnStart() => Child == null ? Status.Success : Result(StartNode(Child));
    protected override Status OnUpdate() => Result(Child.CurrentStatus);
    private static Status Result(Status child) => child is Status.Success or Status.Failure ? child : Status.Waiting;
}
