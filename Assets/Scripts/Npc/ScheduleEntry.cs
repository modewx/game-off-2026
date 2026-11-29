using System;
using UnityEngine;

[Serializable]
public struct ScheduleEntry
{
    public int startHour;
    public int endHour;
    public int minPhase;
    public GameObject start; // where the NPC is placed when the entry begins, if teleportToStart; empty: wherever it is
    public bool teleportToStart;
    public GameObject target;
    public Conversation conversation;
    public Song advanceSong; // TODO borrar viejo sistema

    public PhysicalAppearance appearance;
    public bool Covers(int hour)
    {
        return hour >= startHour && hour < endHour;
    }

}
