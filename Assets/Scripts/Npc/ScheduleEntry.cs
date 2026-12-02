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
    public GameObject hideAt; // once at target it waits here out of sight, and is back at target for its next entry
    public Conversation conversation;
    public Song advanceSong; // TODO borrar viejo sistema

    public PhysicalAppearance appearance;
    public float waitSeconds;    // the Waits above its Schedule Entry: it begins that long after it's picked
    public bool missesIfWaiting; // its hours ending first sets Storyline If Missed

    public bool Covers(int hour)
    {
        return hour >= startHour && hour < endHour;
    }

}
