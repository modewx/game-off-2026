using UnityEngine;
using System.Collections.Generic;

public class NpcSchedule : MonoBehaviour
{
    public List<ScheduleEntry> entries = new();
    public Role role;
    public int phase;
    public List<AutomaticConversation> automaticPhases = new();
    // The rule id (routine) of the entry whose destination Execute Schedule last got this NPC to.
    [System.NonSerialized] public string arrivedOn;

    public int CurrentScheduleIndex
    {
        private set;
        get;
    }

    // Set when this NPC's own graph gives it a Schedule Entry. Rules are kept per role, so an NPC that only shares its role
    // with a rule-driven one (e.g. a hard-coded NPC on NpcTest) keeps following its entries here.
    [System.NonSerialized] public bool followsRules;

    public bool TryGetEntry(int hour, out ScheduleEntry entry)
    {
        if (followsRules)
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
    // Rule-driven NPCs, and NPCs another graph gives Auto Says lines to, don't use phases. A hard-coded NPC sharing its role
    // with a rule-driven one keeps its phases.
    public bool ChattersByRules => followsRules || (!NpcWorld.Instance.HasRules(role) && NpcWorld.Instance.HasChatter(role));

    public bool TryGetAutomaticPhase(out AutomaticConversation current)
    {
        if (ChattersByRules) return NpcWorld.Instance.TryGetChatter(role, out current);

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
