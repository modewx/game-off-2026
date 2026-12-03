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
    NoValue,
    Idle,
    Walking,
    Talking,
    Running
}

[BlackboardEnum]
public enum DrunkLevel
{
    NoValue,
    Sober,
    Tipsy,
    Drunk,
    Wasted
}

[BlackboardEnum]
public enum Activity
{
    NoValue,
    None,
    Dancing
}

public enum SongReaction
{
    None,
    Worked,
    Failed,
}

[BlackboardEnum]
public enum InteractState
{
    NoInteract,
    ReadyToInteract,
}

[BlackboardEnum]
public enum PhysicalAppearance
{
    NoValue,
    Visible,
    Invisible,
}

[BlackboardEnum]
public enum BodyType
{
    NoValue,
    Female,
    Male,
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

// A song that worked on the NPC (see When Heard), once per routine it worked in.
[Serializable]
public struct ListenRegister
{
    public string songId;  // Song.Id
    public string routine; // the rule it was following; empty without rules
    public int cycle;      // NpcWorld.Cycle: routine ids come back every cycle, so an NPC that keeps its state can hear it again
}


[Serializable]
public struct InternalStateData : IEquatable<InternalStateData>
{
    public string conversationNodeId;
    public string navigationTargetId;
    public string routine;   // id of the rule being followed
    public string cameFrom;  // the rule followed before it
    public string startedOn; // the rule Execute Schedule last set off on, so after a rewind it isn't sent back to the start
    public string arrivedOn; // the rule whose destination it last got to
    public float arrivedAt;  // world clock when it got there
    public string begunOn;   // the rule whose Waits ended, so its entry began
    public float waitsUntil; // world clock when the Waits of the rule it follows end
    public EmotionalState variableDeFelicidad;
    public NavigationState navigationState;
    public DrunkLevel drunk;
    public Activity activity;
    public SongReaction songReaction;
    public float songReactionAt; // Time.time it was sung to, which tells one song from the next
    public bool burning;
    public InteractState interactState;
    public Role characterRole;
    public Role physicalRole;

    public PhysicalAppearance physicalAppearance;
    public BodyType bodyType;

    public int hour;
    public const string DefaultStoryline = "Phase_0_Default"; // every NPC starts here
    public string storyline;          // e.g. "Phase_0_Priest_Is_Worried"
    public string previousStoryline;  // set automatically when storyline changes

    public bool possessed;
    public bool shifgrethorBroken;

    public List<ListenRegister> songsListened; // in the order they worked

    public List<string> conversationsSeen;

    public List<string> repliesAnswered; // its CanReply lines the player answered with a song that worked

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
        startedOn ??= string.Empty;
        arrivedOn ??= string.Empty;
        begunOn ??= string.Empty;
        if (string.IsNullOrEmpty(storyline)) storyline = DefaultStoryline;
        if (variableDeFelicidad == EmotionalState.NoValue) variableDeFelicidad = EmotionalState.Neutral;
        if (navigationState == NavigationState.NoValue) navigationState = NavigationState.Idle;
        if (drunk == DrunkLevel.NoValue) drunk = DrunkLevel.Sober;
        if (activity == Activity.NoValue) activity = Activity.None;
        if (physicalAppearance == PhysicalAppearance.NoValue) physicalAppearance = PhysicalAppearance.Visible;
        previousStoryline ??= string.Empty;
        songsListened ??= new List<ListenRegister>();
        conversationsSeen ??= new List<string>();
        repliesAnswered ??= new List<string>();
        facts ??= new List<Fact>();
    }

    public InternalStateData Clone()
    {
        InternalStateData copy = this;
        copy.songsListened = Copy(songsListened);
        copy.conversationsSeen = Copy(conversationsSeen);
        copy.repliesAnswered = Copy(repliesAnswered);
        copy.facts = Copy(facts);
        return copy;
    }

    public bool HasAnswered(string line) => repliesAnswered != null && repliesAnswered.Contains(line);

    // a new list, like Heard
    public InternalStateData Answered(string line)
    {
        if (HasAnswered(line)) return this;
        InternalStateData copy = this;
        copy.repliesAnswered = Copy(repliesAnswered);
        copy.repliesAnswered.Add(line);
        return copy;
    }

    // How many routines the song worked in.
    public int TimesHeard(Song song)
    {
        int times = 0;
        if (songsListened == null) return times;
        foreach (ListenRegister heard in songsListened)
            if (heard.songId == song.Id) times++;
        return times;
    }

    // How many different songs worked.
    public int SongsHeard
    {
        get
        {
            var songs = new HashSet<string>();
            if (songsListened != null)
                foreach (ListenRegister heard in songsListened) songs.Add(heard.songId);
            return songs.Count;
        }
    }

    // inCycle null: in any cycle
    public bool HeardIn(Song song, string inRoutine, int? inCycle)
    {
        if (songsListened == null) return false;
        foreach (ListenRegister heard in songsListened)
            if (heard.songId == song.Id && heard.routine == (inRoutine ?? string.Empty) && (inCycle == null || heard.cycle == inCycle)) return true;
        return false;
    }

    // A new list: state copies share the old one. key: the Fact asset's name.
    public InternalStateData WithFact(string key, float value)
    {
        InternalStateData copy = this;
        copy.facts = facts != null ? new List<Fact>(facts) : new List<Fact>();
        int at = copy.facts.FindIndex(f => f.key == key);
        if (at >= 0) copy.facts[at] = new Fact { key = key, value = value };
        else copy.facts.Add(new Fact { key = key, value = value });
        return copy;
    }

    // A new list: state copies share the old one.
    public InternalStateData Heard(Song song, int cycle)
    {
        string at = routine ?? string.Empty;
        if (HeardIn(song, at, cycle)) return this;
        var heard = songsListened != null ? new List<ListenRegister>(songsListened) : new List<ListenRegister>();
        heard.Add(new ListenRegister { songId = song.Id, routine = at, cycle = cycle });
        InternalStateData copy = this;
        copy.songsListened = heard;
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
        && Text(startedOn) == Text(other.startedOn)
        && Text(arrivedOn) == Text(other.arrivedOn)
        && arrivedAt == other.arrivedAt
        && Text(begunOn) == Text(other.begunOn)
        && waitsUntil == other.waitsUntil
        && variableDeFelicidad == other.variableDeFelicidad
        && navigationState == other.navigationState
        && drunk == other.drunk
        && activity == other.activity
        && songReaction == other.songReaction
        && songReactionAt == other.songReactionAt
        && physicalAppearance == other.physicalAppearance
        && bodyType == other.bodyType
        && burning == other.burning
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
        && SameItems(repliesAnswered, other.repliesAnswered)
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
        hash.Add(Text(startedOn));
        hash.Add(Text(arrivedOn));
        hash.Add(arrivedAt);
        hash.Add(Text(begunOn));
        hash.Add(waitsUntil);
        hash.Add(variableDeFelicidad);
        hash.Add(navigationState);
        hash.Add(physicalAppearance);
        hash.Add(bodyType);
        hash.Add(drunk);
        hash.Add(activity);
        hash.Add(songReaction);
        hash.Add(songReactionAt);
        hash.Add(burning);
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
        AddItems(ref hash, repliesAnswered);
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