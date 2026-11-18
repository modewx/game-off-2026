using UnityEngine;
using System.Collections.Generic;
using UnityEngine.AI;

public class NpcSchedule : MonoBehaviour
{
    public List<ScheduleEntry> entries = new();
    public Role role;
    public int phase;
    public string idleLine;
    public string walkingLine;

    public int CurrentScheduleIndex
    {
        private set;
        get;
    }

    public bool TryGetEntry(int hour, out ScheduleEntry entry)
    {
        if (TryGetComponent(out InternalState _))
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
    public string CurrentIdleLine()
    {
        var agent = GetComponent<NavMeshAgent>();
        bool walking = agent != null && agent.isOnNavMesh && agent.hasPath &&
    agent.remainingDistance > 0.3f;
        if (walking && !string.IsNullOrEmpty(walkingLine)) return walkingLine;
        if (TryGetEntry(GetCurrentHour(), out var entry) && !string.IsNullOrEmpty(entry.idleLine)) return entry.idleLine;
        return string.IsNullOrEmpty(idleLine) ? "..." : idleLine;
    }

    public void Reset()
    {
        CurrentScheduleIndex = 0;
    }
}
