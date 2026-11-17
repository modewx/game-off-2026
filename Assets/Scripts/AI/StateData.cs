using System;
using UnityEngine;
using System.Collections.Generic;
using Unity.Behavior;
using System.Collections.Specialized;

[BlackboardEnum]
public enum EmotionalState
{
    Neutral,
    Happy,
    Sad,
    Angry,
}

[BlackboardEnum]
public enum Role
{
    Default = 0,
    King = 1,
    Queen = 2,
    Inquisitor = 3,
    RedBaron = 4,
    Chancellor = 5,
    Knight = 6,
    Princess = 7,
    Priest = 8,
    Treasurer = 9,
    Duchess = 10,
    Commander = 11,
    Devil = 12
}

[BlackboardEnum]
public enum Conciousness
{
    Awake,
    Sleep,
    Unconciouss
}

[BlackboardEnum]
public enum NavigationState
{
    Idle,
    Walking,
    Talking
}

[BlackboardEnum]
public enum InteractState
{
    NoInteract,
    ReadyToInteract,
}

// [BlackboardEnum]
// public enum Area
// {
//     Throne,
// }

[Serializable]
public struct ListenRegister
{
    public int songId;
    public bool listened;
}

[Serializable]
public struct InternalStateData
{
    public int conversationNodeId;

    public int navigationTargetId;
    public EmotionalState variableDeFelicidad;
    public NavigationState navigationState;
    public InteractState interactState;
    public Role role;
    public bool possessed;
    public bool shifgrethorBroken;

    public List<ListenRegister> songsListened;

    public List<int> songListenOrder;



    // Maybe player interaction graph

    // public float TimerTargetSeconds;
    //private float timerAccumulationSeconds;

    // public InternalStateData()
    // {
    //     navigationState = NavigationState.Idle;
    //     variableDeFelicidad = EmotionalState.Neutral;
    //     role = Role.Default;


    //     possessed = false;

    //     TimerTargetSeconds = 0.0f;
    //     timerAccumulationSeconds = 0.0f;
    //     shifgrethorBroken = false;
    // }

    //private  
    // public void AdvanceTimer(float deltaTime)
    // {
    //     timerAccumulationSeconds += deltaTime;
    // }

    // public void ResetCurrentTimer()
    // {
    //     timerAccumulationSeconds = 0.0f;
    // }
    // public float GetCurrentTimer()
    // {
    //     return timerAccumulationSeconds;
    // }
} 