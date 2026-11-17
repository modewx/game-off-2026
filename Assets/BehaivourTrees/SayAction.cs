using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Say", story: "[Npc] Says [Line] for [LengthSeconds]", category: "Action", id: "869b57fd082ed81e2e656244f06f52be")]
public partial class SayAction : Action
{
    [SerializeReference] public BlackboardVariable<Role> Npc;
    [SerializeReference] public BlackboardVariable<string> Line;
    [SerializeReference] public BlackboardVariable<float> LengthSeconds = new BlackboardVariable<float>(2.0f);

    protected override Status OnStart()
    {
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

