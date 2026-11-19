using System;
using Unity.Behavior;

// Runs its children left to right like a Sequence: a failing child stops the rest.
[Serializable]
public abstract class InOrderComposite : Composite
{
    private int m_CurrentChild;

    protected Status RunChildren()
    {
        m_CurrentChild = -1;
        return RunNextChildren();
    }

    protected override Status OnUpdate()
    {
        Status status = Children[m_CurrentChild].CurrentStatus;
        if (status == Status.Success) return RunNextChildren();
        return status == Status.Failure ? Finished(Status.Failure) : Status.Waiting;
    }

    // Called once with Success after the last child, or with Failure when a child fails.
    protected virtual Status Finished(Status result) => result;

    private Status RunNextChildren()
    {
        while (++m_CurrentChild < Children.Count)
        {
            Status status = StartNode(Children[m_CurrentChild]);
            if (status == Status.Failure) return Finished(Status.Failure);
            if (status != Status.Success) return Status.Waiting;
        }
        return Finished(Status.Success);
    }
}
