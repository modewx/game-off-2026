using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
[Serializable]
public abstract class StateAction : Action
{
    private InternalState m_State;
    protected InternalState State => m_State != null ? m_State : (m_State = GameObject.GetComponent<InternalState>());

    protected void SetModes(NavigationState navigation, InteractState interact)
    {
        if (State == null) return;
        State.data.navigationState = navigation;
        State.data.interactState = interact;
    }
}