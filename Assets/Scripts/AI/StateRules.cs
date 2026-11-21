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

// Only fields with a value are part of the pattern: NoValue and empty text are ignored.
[Serializable]
public struct StatePattern
{
    public EmotionalState emotion;
    public OptionalBool shifgrethorBroken;
    public string routine;
    public string cameFrom;
    public string storyline;
    public string previousStoryline;

    public bool HasStoryline => Has(storyline);
    public bool HasPreviousStoryline => Has(previousStoryline);

    public int Count =>
        (emotion != EmotionalState.NoValue ? 1 : 0) + (shifgrethorBroken != OptionalBool.NoValue ? 1 : 0)
        + (Has(routine) ? 1 : 0) + (Has(cameFrom) ? 1 : 0) + (HasStoryline ? 1 : 0) + (HasPreviousStoryline ? 1 : 0);

    public InternalStateData ApplyTo(InternalStateData state)
    {
        if (emotion != EmotionalState.NoValue) state.variableDeFelicidad = emotion;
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

    // The copy differs only in fields with a value, so equal means every one of them matches.
    public bool Matches(InternalStateData state) => ApplyTo(state).Equals(state);

    public override string ToString()
    {
        var parts = new List<string>();
        if (emotion != EmotionalState.NoValue) parts.Add($"Emotion = {emotion}");
        if (shifgrethorBroken != OptionalBool.NoValue) parts.Add($"ShifgrethorBroken = {shifgrethorBroken}");
        if (Has(routine)) parts.Add($"Routine = {routine}");
        if (Has(cameFrom)) parts.Add($"CameFrom = {cameFrom}");
        if (HasStoryline) parts.Add($"Storyline = {storyline}");
        if (HasPreviousStoryline) parts.Add($"PreviousStoryline = {previousStoryline}");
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
}

[Serializable]
public struct StateEffect
{
    public Role who;
    public StatePattern pattern;
}

public class Rule
{
    public string id;
    public Role owner;
    public List<StateCondition> conditions;
    public ScheduleEntry entry;
}

public class Chatter
{
    public Role owner;
    public List<StateCondition> conditions;
    public AutomaticConversation phase;
}

public class InvalidSong
{
    public Role owner;
    public Song song;
    public List<StateCondition> conditions;
}

public class SongEffect
{
    public Role owner;
    public Song song;
    public List<StateCondition> conditions;
    public StateEffect effect;
}

// How a Say Auto under On Song changes the NPC's chatter when it hears the song.
[BlackboardEnum]
public enum AutoSayMode
{
    Reply,       // said Loop Times times (once if -1), then the chatter before it carries on
    Replace,     // said instead of the current chatter
    InsertAfter, // added after the current chatter's lines, looping with this Say Auto's settings
}

public class SongChatter
{
    public Role owner;   // the NPC the song is sung to
    public Role speaker; // the NPC that says the lines
    public Song song;
    public List<StateCondition> conditions;
    public AutomaticConversation phase;
    public AutoSayMode mode;
}
