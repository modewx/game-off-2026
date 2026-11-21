using UnityEngine;
using System.Collections.Generic;

public class NpcSchedule : MonoBehaviour
{
    public List<ScheduleEntry> entries = new();
    public Role role;
    public int phase;
    public List<AutomaticConversation> automaticPhases = new();
    // Set by Execute Schedule's Teleport To Start Location.
    [System.NonSerialized] public bool teleportsToStart = true;

    public int CurrentScheduleIndex
    {
        private set;
        get;
    }

    public bool TryGetEntry(int hour, out ScheduleEntry entry)
    {
        if (NpcWorld.Instance.HasRules(role))
            return NpcWorld.Instance.TrySelect(role, hour, out entry);

        entry = default;
        bool found = false;
        foreach (var candidate in entries)
        {
            if (!candidate.Covers(hour) || candidate.minPhase > phase) continue;
            if (found && candidate.minPhase <= entry.minPhase) continue;
            entry = candidate;
            found = true;
        }
        return found;
    }

    public bool AdvanceSchedule()
    {
        if (CurrentScheduleIndex < entries.Count)
        {
            CurrentScheduleIndex += 1;
            return true;
        }
        Debug.LogError($"*** NpcSchedule[AdvanceSchedule]: CurrentScheduleIndex: {CurrentScheduleIndex}, could not advance schedule index would be larger than all schedules {entries.Count}");
        return false;
    }

    public int GetCurrentHour()
    {
        return AdvancingClock.Instance.Hour;
    }
    public bool TryGetAutomaticPhase(out AutomaticConversation current)
    {
        // Rule-driven NPCs, and NPCs another graph gives Auto Says lines to, don't use phases.
        if (NpcWorld.Instance.HasRules(role) || NpcWorld.Instance.HasChatter(role)) return NpcWorld.Instance.TryGetChatter(role, out current);

        current = default;
        bool found = false;
        foreach (var candidate in automaticPhases)
        {
            if (candidate.phase > phase || (found && candidate.phase <= current.phase)) continue;
            current = candidate;
            found = true;
        }
        return found;
    }

    public void Reset()
    {
        CurrentScheduleIndex = 0;
    }
}
