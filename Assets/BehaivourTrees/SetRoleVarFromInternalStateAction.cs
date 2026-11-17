using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SetVariableFromInternalState", story: "Sets [Variable] from [internalstate]", category: "Action", id: "04497df658cb28f1ae4f29fde3d035a5")]
public partial class SetRoleVarFromInternalStateAction : Action
{
    [SerializeReference] public BlackboardVariable<Role> variable;
    [SerializeReference] public BlackboardVariable<InternalState> internalState;

    protected override Status OnStart()
    {
        variable.Value = internalState.Value.data.characterRole;
        return Status.Success;
    }

    // protected override Status OnUpdate()
    // {
    //     return Status.Success;
    // }

    protected override void OnEnd()
    {
    }
}

