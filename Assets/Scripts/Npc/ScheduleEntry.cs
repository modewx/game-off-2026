using System;

[Serializable]
public struct ScheduleEntry
{
    public int startHour;
    public int endHour;
    public PlaceId placeId;
    public bool Covers(int hour)
    {
        return hour >= startHour && hour < endHour;
    }

}
