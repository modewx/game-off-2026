using System;
using UnityEngine;

[Serializable]
public struct ScheduleEntry
{
    public int startHour;
    public int endHour;
    public GameObject target;
    public bool Covers(int hour)
    {
        return hour >= startHour && hour < endHour;
    }

}
