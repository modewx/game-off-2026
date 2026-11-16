using UnityEngine;
using System.Collections.Generic;

public class NpcSchedule : MonoBehaviour
{
    public List<ScheduleEntry> entries = new();
    public int startingPhase;

    public int CurrentScheduleIndex
    {
        private set;
        get;
    }

    public bool TryGetEntry(int hour, out ScheduleEntry entry)
    {
        entry = default;
        bool found = false;
        foreach (var candidate in entries)
        {
            if (candidate.Covers(hour))
            {
                if (!candidate.Covers(hour) || candidate.minPhase > startingPhase) continue;
                if (found && candidate.minPhase <= entry.minPhase) continue;
                entry = candidate;
                found = true;
            }
            return found;
        }

        entry = default;
        return false;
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

    public void Reset()
    {
        CurrentScheduleIndex = 0;
    }
}
