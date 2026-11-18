// Nodes that implement this get the Schedule Entry variable of child
public interface IUsesScheduleEntry
{
    void SetScheduleEntry(ScheduleEntryModifier entry);

    // The Schedule Entry above this node, or null if it isn't under one.
    ScheduleEntryModifier GetScheduleEntry();
}
