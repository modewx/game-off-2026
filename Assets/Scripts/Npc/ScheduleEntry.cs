using System;
using UnityEngine;

[Serializable]
public struct ScheduleEntry
{
    public int startHour;
    public int endHour;
    public int minPhase;
    public GameObject start; // where the NPC is placed when the entry begins; empty: wherever it is
    public GameObject target;
    public Conversation conversation;
    public Song advanceSong;
    public bool Covers(int hour)
    {
        return hour >= startHour && hour < endHour;
    }

}
