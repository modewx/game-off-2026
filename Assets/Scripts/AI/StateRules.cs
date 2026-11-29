using System;
using System.Collections.Generic;
using Unity.Behavior;

// A yes/no that can also be left unset, for patterns.
[BlackboardEnum]
public enum OptionalBool
{
    NoValue,
    False,
    True,
}

[BlackboardEnum]
public enum NumberCompare
{
    Is,
    AtLeast,
    Below,
}

public static class NumberCompareExtensions
{
    public static bool Holds(this NumberCompare compare, float value, float to) => compare switch
    {
        NumberCompare.AtLeast => value >= to,
        NumberCompare.Below => value < to,
        _ => value == to,
    };
}

// Only fields with a value are part of the pattern: NoValue and empty text are ignored.
[Serializable]
public struct StatePattern
{
    public EmotionalState emotion;
    public NavigationState navigation;
    public DrunkLevel drunk;
    public Activity activity;
    public PhysicalAppearance physicalAppearance;
    public OptionalBool burning;
    public OptionalBool shifgrethorBroken;
    public string routine;
    public string cameFrom;
    public string storyline;
    public string previousStoryline;
    public FactAsset fact;
    public NumberCompare factCompare; // how a condition compares it; an effect just sets it
    public float factValue;

    public bool HasStoryline => Has(storyline);
    public bool HasPreviousStoryline => Has(previousStoryline);
    public bool HasFact => fact != null;

    public int Count =>
        (emotion != EmotionalState.NoValue ? 1 : 0) + (shifgrethorBroken != OptionalBool.NoValue ? 1 : 0)
        + (navigation != NavigationState.NoValue ? 1 : 0) + (drunk != DrunkLevel.NoValue ? 1 : 0)
        + (activity != Activity.NoValue ? 1 : 0) + (burning != OptionalBool.NoValue ? 1 : 0)
        + (Has(routine) ? 1 : 0) + (Has(cameFrom) ? 1 : 0) + (HasStoryline ? 1 : 0) + (HasPreviousStoryline ? 1 : 0)
        + (HasFact ? 1 : 0);

    public InternalStateData ApplyTo(InternalStateData state)
    {
        state = ApplyValues(state);
        if (HasFact)
        {
            // A new list: state copies share the old one.
            var facts = state.facts != null ? new List<Fact>(state.facts) : new List<Fact>();
            string key = fact.Id;
            int at = facts.FindIndex(f => f.key == key);
            if (at >= 0) facts[at] = new Fact { key = key, value = factValue };
            else facts.Add(new Fact { key = key, value = factValue });
            state.facts = facts;
        }
        return state;
    }

    // The copy differs only in fields with a value, so equal means every one of them matches.
    public bool Matches(InternalStateData state) =>
        ApplyValues(state).Equals(state) && (!HasFact || factCompare.Holds(FactOf(state, fact), factValue));

    // Its Default until something sets it.
    public static float FactOf(InternalStateData state, FactAsset fact)
    {
        if (state.facts != null)
        {
            foreach (Fact known in state.facts)
                if (known.key == fact.Id) return known.value;
        }
        return fact.Default;
    }

    private InternalStateData ApplyValues(InternalStateData state)
    {
        if (emotion != EmotionalState.NoValue) state.variableDeFelicidad = emotion;
        if (navigation != NavigationState.NoValue) state.navigationState = navigation;
        if (drunk != DrunkLevel.NoValue) state.drunk = drunk;
        if (activity != Activity.NoValue) state.activity = activity;
        if (physicalAppearance != PhysicalAppearance.NoValue) state.physicalAppearance = physicalAppearance;
        if (burning != OptionalBool.NoValue) state.burning = burning == OptionalBool.True;
        if (shifgrethorBroken != OptionalBool.NoValue) state.shifgrethorBroken = shifgrethorBroken == OptionalBool.True;
        if (Has(routine)) state.routine = routine;
        if (Has(cameFrom)) state.cameFrom = cameFrom;
        if (HasStoryline && state.storyline != storyline)
        {
            state.previousStoryline = state.storyline;
            state.storyline = storyline;
        }
        if (HasPreviousStoryline) state.previousStoryline = previousStoryline;
        return state;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (emotion != EmotionalState.NoValue) parts.Add($"Emotion = {emotion}");
        if (navigation != NavigationState.NoValue) parts.Add($"Navigation = {navigation}");
        if (drunk != DrunkLevel.NoValue) parts.Add($"Drunk = {drunk}");
        if (activity != Activity.NoValue) parts.Add($"Activity = {activity}");
        if (burning != OptionalBool.NoValue) parts.Add($"Burning = {burning}");
        if (shifgrethorBroken != OptionalBool.NoValue) parts.Add($"ShifgrethorBroken = {shifgrethorBroken}");
        if (Has(routine)) parts.Add($"Routine = {routine}");
        if (Has(cameFrom)) parts.Add($"CameFrom = {cameFrom}");
        if (HasStoryline) parts.Add($"Storyline = {storyline}");
        if (HasPreviousStoryline) parts.Add($"PreviousStoryline = {previousStoryline}");
        if (HasFact) parts.Add($"Fact {fact.Id} {(factCompare == NumberCompare.Is ? "=" : factCompare.ToString())} {fact.Format(factValue)}");
        return string.Join(", ", parts);
    }

    private static bool Has(string value) => !string.IsNullOrWhiteSpace(value);
}

[Serializable]
public struct StateCondition
{
    public Role who; // Default = the NPC that owns the rule
    public bool negate;
    public StatePattern pattern;
    [NonSerialized] public PlayerCondition player; // from a When Player or On Player: checked instead of the pattern, from who
    [NonSerialized] public HeardCondition heard;   // from a When Heard: checked instead of the pattern

    public int Count => pattern.Count + (player != null ? 1 : 0) + (heard != null ? 1 : 0);

    public override string ToString() =>
        (negate ? "not " : "") + (player != null ? player.ToString() : heard != null ? heard.ToString() : pattern.ToString());
}

// How many routines a song worked in, or with no song how many different songs worked.
public class HeardCondition
{
    public Song song;
    public NumberCompare compare;
    public int times;

    public bool Holds(InternalStateData state) => compare.Holds(song != null ? state.TimesHeard(song) : state.SongsHeard, times);
    public override string ToString() => $"{(song != null ? $"heard {song.name}" : "songs heard")} {compare} {times}";
}

[Serializable]
public struct StateEffect
{
    public Role who;
    public StatePattern pattern;
    public bool resetsCycle;
}

public class Rule
{
    public string id;
    public Role owner;
    public int priority; // its Schedule Entry's: ranks before everything else
    public List<StateCondition> conditions;
    public ScheduleEntry entry;
}

public class Chatter
{
    public Role owner;
    public List<StateCondition> conditions;
    public AutomaticConversation phase;

    // An empty Say Auto with Mode Replace: never said, it only drops the chatter before it in the chain.
    public bool FlagOnly => phase.lines == null || phase.lines.Count == 0;
}

public class InvalidSong
{
    public Role owner;
    public Song song;
    public List<StateCondition> conditions;
}

// A Set under On Player: applies each time all its conditions, the On Player's check last, start to hold within its hours.
public class PlayerTrigger
{
    public Role owner;
    public List<StateCondition> conditions;
    public int startHour;
    public int endHour = int.MaxValue;
    public StateEffect effect;
    public bool held;
}

// A Conversation Interaction under On Player: queued each time all its conditions, the On Player's check last, start to
// hold within its hours, and played once the player is free, whatever entry or storyline its NPC is on.
public class TriggeredConversation
{
    public Role owner;
    public List<StateCondition> conditions;
    public int startHour;
    public int endHour = int.MaxValue;
    public Conversation conversation;
    public bool held;
    public bool queued;
}

public class SongEffect
{
    public Role owner;
    public Song song;
    public List<StateCondition> conditions;
    public StateEffect effect;
    public bool everyoneHears; // its On Song's All Listeners Hear
}

// When a Say Auto's first line can be said. It only holds back the start: once started, it carries on as usual.
[BlackboardEnum]
public enum ChatterStart
{
    Whenever,
    OnArrival, // once the NPC has reached its entry's destination (at once with none)
}

// How a Say Auto joins the NPC's other chatter. The numbers are what graphs saved, so they can't change.
[BlackboardEnum]
public enum AutoSayMode
{
    Default = 0,     // competes with the other Default ones, the most specific Whens winning and cuts the previous entry's chatter
    Replace = 1,     // the chatter before it stops
    InsertAfter = 2, // said after the chatter before it
    Reply = 3,       // said before the chatter before it, which then carries on
}

public class SongChatter
{
    public Role owner;   // the NPC the song is sung to
    public Role speaker; // the NPC that says the lines
    public Song song;
    public List<StateCondition> conditions;
    public AutomaticConversation phase;
    public AutoSayMode mode;
    public bool everyoneHears; // its On Song's All Listeners Hear
}

// A Set State or Set Storyline under a Conversation Interaction, applied when that interaction's wait ends.
public class DelayedEffect
{
    public List<StateCondition> conditions;
    public StateEffect effect;
}

// A Say Auto under a Conversation Interaction whose lines end (Loop Times above 0) and whose Wait Timeout isn't 0.
public class ChatterWait
{
    public Chatter chatter;
    public float timeout; // seconds it may hold the wait once only limited Say Autos are left; -1: until its last line
    public bool started;
    public bool finished;
    public bool skipped;
}

// What the Set nodes under a Conversation Interaction wait for: the player hearing its conversation for the first time,
// and its Say Autos that end. At the latest they apply when the entry's hours end, if the conversation was heard.
public class InteractionWait
{
    public Role owner;
    public string entryId;
    public int startHour;
    public int endHour;
    public Conversation conversation; // null: only Say Autos
    public readonly List<DelayedEffect> effects = new();
    public readonly List<ChatterWait> chatter = new();
    public bool active; // the NPC has followed the entry
    public bool heard;
    public bool done;
    public float idleSeconds; // how long only Say Autos that haven't started have been left

    public bool HoursEnded(int hour) => hour == AdvancingClock.DayOver || hour >= endHour;
    public string Name => conversation != null ? NpcWorld.Label(conversation) : $"{entryId}'s Say Auto";
}
