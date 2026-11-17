using System;
using UnityEngine;

[Serializable]
public struct ScheduleEntry
{
    public int startHour;
    public int endHour;
    public int minPhase;
    public GameObject target;
    public Conversation conversation;
    public Song advanceSong;
    public string idleLine;
    public bool Covers(int hour)
    {
        return hour >= startHour && hour < endHour;
    }

}
