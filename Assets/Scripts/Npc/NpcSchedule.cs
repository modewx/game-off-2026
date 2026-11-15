using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "NPC/Schedule")]
public class NpcSchedule : ScriptableObject
{
    public List<ScheduleEntry> entries = new();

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
}
