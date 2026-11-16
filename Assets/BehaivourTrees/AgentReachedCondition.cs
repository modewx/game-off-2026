using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "AgentReached", story: "[Agent] Reached [Target]", category: "Conditions", id: "730ce2c255dfe870dcfd889f73dac72a")]
public partial class AgentReachedCondition : Condition
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    public override bool IsTrue()
    {
        return Vector3.Distance(Target.Value.transform.position, Agent.Value.transform.position) <= 0.5f;
    }

    public override void OnStart()
    {
    }

    public override void OnEnd()
    {
    }
}
