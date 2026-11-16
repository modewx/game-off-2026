using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class NpcSchedule : MonoBehaviour
{
    public List<ScheduleEntry> entries = new();

    private AdvancingClock clock;

    public int CurrentScheduleIndex
    {
        private set;
        get;
    }

    public void OnStart()
    {
        clock = GameObject.Find("WorldClock").GetComponent<AdvancingClock>();
        Reset();
    }

    public bool TryGetEntry(int hour, out ScheduleEntry entry)
    {
        foreach (var candidate in entries)
        {
            if (candidate.Covers(hour))
            {
                entry = candidate;
                return true;
            }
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
        return clock.Hour;
    }

    public void Reset()
    {
        CurrentScheduleIndex = 0;
    }
}
