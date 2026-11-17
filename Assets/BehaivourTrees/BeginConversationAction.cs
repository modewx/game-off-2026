using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "BeginConversation", story: "Begins [Conversation]", category: "Action", id: "869dbe0443660d6d08e76fa823438118")]
public partial class BeginConversationAction : Action
{

    [SerializeReference] public BlackboardVariable<Conversation> Conversation;

    private Conversation m_Instance; // owned by this node, one per agent

    protected override Status OnStart()
    {
        if (m_Instance == null)
        {
            m_Instance = ScriptableObject.CreateInstance<Conversation>();
        }
        m_Instance.lines.Clear();
        Conversation.Value = m_Instance;
        return Status.Success;
    }
}

