using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

// Runs its children in order, like a Sequence, but only on the NPC whose NpcSchedule has this role; every other NPC skips them.
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "For Role", story: "For [Role]", category: "Rules", id: "71eb4978e93141159170540c36ac1ae3")]
public partial class ForRoleModifier : InOrderComposite
{
    [SerializeReference] public BlackboardVariable<Role> Role;

    protected override Status OnStart()
    {
        if (!GameObject.TryGetComponent(out NpcSchedule schedule))
        {
            LogFailure("For Role needs an NpcSchedule on the agent.", isError: true);
            return Status.Failure;
        }
        return schedule.role == Role.ValueOrDefault() ? RunChildren() : Status.Success;
    }
}
