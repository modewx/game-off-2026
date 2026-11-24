using System;
using UnityEngine;
using System.Collections.Generic;
using Unity.Behavior;
using System.Collections.Specialized;

[BlackboardEnum]
public enum EmotionalState
{
    NoValue,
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
    Devil = 12,
    ShadowPeople = 13
}

[BlackboardEnum]
public enum Conciousness
{
    NoValue,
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

[Serializable]
public struct Fact
{
    public string key;  // its FactAsset's name
    public float value; // a Bool is 1 or 0
}

// [BlackboardEnum]
// public enum Area
// {
//     Throne,
// }

[Serializable]
public struct ListenRegister
{
    public string songId;
    public bool listened;
}


[Serializable]
public struct InternalStateData : IEquatable<InternalStateData>
{
    public string conversationNodeId;
    public string navigationTargetId;
    public string routine;   // id of the rule being followed
    public string cameFrom;  // the rule followed before it
    public EmotionalState variableDeFelicidad;
    public NavigationState navigationState;
    public InteractState interactState;
    public Role characterRole;
    public Role physicalRole;

    public int hour;
    public const string DefaultStoryline = "Phase_0_Default"; // every NPC starts here
    public string storyline;          // e.g. "Phase_0_Priest_Is_Worried"
    public string previousStoryline;  // set automatically when storyline changes

    public bool possessed;
    public bool shifgrethorBroken;

    public List<ListenRegister> songsListened;

    public List<string> conversationsSeen;

    // public List<string> songListenOrder;

    public List<Fact> facts;


    public static InternalStateData Create()
    {
        var state = new InternalStateData();
        state.EnsureInitialized();
        return state;
    }

    // Fills in anything missing, e.g. after loading an old save.
    public void EnsureInitialized()
    {
        conversationNodeId ??= string.Empty;
        navigationTargetId ??= string.Empty;
        routine ??= string.Empty;
        cameFrom ??= string.Empty;
        if (string.IsNullOrEmpty(storyline)) storyline = DefaultStoryline;
        previousStoryline ??= string.Empty;
        songsListened ??= new List<ListenRegister>();
        conversationsSeen ??= new List<string>();
        facts ??= new List<Fact>();
    }

    public InternalStateData Clone()
    {
        InternalStateData copy = this;
        copy.songsListened = Copy(songsListened);
        copy.conversationsSeen = Copy(conversationsSeen);
        copy.facts = Copy(facts);
        return copy;
    }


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

    public bool Equals(InternalStateData other) =>
        Text(conversationNodeId) == Text(other.conversationNodeId)
        && Text(navigationTargetId) == Text(other.navigationTargetId)
        && Text(routine) == Text(other.routine)
        && Text(cameFrom) == Text(other.cameFrom)
        && variableDeFelicidad == other.variableDeFelicidad
        && navigationState == other.navigationState
        && interactState == other.interactState
        && characterRole == other.characterRole
        && physicalRole == other.physicalRole
        && hour == other.hour
        && Text(storyline) == Text(other.storyline)
        && Text(previousStoryline) == Text(other.previousStoryline)
        && possessed == other.possessed
        && shifgrethorBroken == other.shifgrethorBroken
        && SameItems(songsListened, other.songsListened)
        && SameItems(conversationsSeen, other.conversationsSeen)
        && SameItems(facts, other.facts);

    public override bool Equals(object obj) => obj is InternalStateData other && Equals(other);

    // For a struct, == can mean "same values". It doesn't exist unless you define it.
    public static bool operator ==(InternalStateData a, InternalStateData b) => a.Equals(b);
    public static bool operator !=(InternalStateData a, InternalStateData b) => !a.Equals(b);

    
     public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Text(conversationNodeId));
        hash.Add(Text(navigationTargetId));
        hash.Add(Text(routine));
        hash.Add(Text(cameFrom));
        hash.Add(variableDeFelicidad);
        hash.Add(navigationState);
        hash.Add(interactState);
        hash.Add(characterRole);
        hash.Add(physicalRole);
        hash.Add(hour);
        hash.Add(Text(storyline));
        hash.Add(Text(previousStoryline));
        hash.Add(possessed);
        hash.Add(shifgrethorBroken);
        AddItems(ref hash, songsListened);
        AddItems(ref hash, conversationsSeen);
        AddItems(ref hash, facts);
        return hash.ToHashCode();
    }


    // helpers

    private static string Text(string value) => value ?? string.Empty;

    private static List<T> Copy<T>(List<T> list) => list != null ? new List<T>(list) : new List<T>();

    private static bool SameItems<T>(List<T> a, List<T> b)
    {
        int count = a?.Count ?? 0;
        if (count != (b?.Count ?? 0)) return false;
        for (int i = 0; i < count; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    private static void AddItems<T>(ref HashCode hash, List<T> items)
    {
        if (items == null) return;
        foreach (T item in items) hash.Add(item);
    }
} 