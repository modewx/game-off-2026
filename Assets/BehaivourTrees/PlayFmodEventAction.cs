using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using FMODUnity;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "PlayFMODEvent", story: "Play FMOD [Event]", category: "Action", id: "57f0ba00898a50c18cd62c86717964a1")]
public partial class PlayFmodEventAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<string> Event;

    protected override Status OnStart()
    {
        RuntimeManager.PlayOneShot(Event.Value, Self.Value.transform.position);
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

