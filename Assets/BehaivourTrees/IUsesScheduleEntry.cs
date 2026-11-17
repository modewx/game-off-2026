// Nodes that implement this get the Schedule Entry they sit under.
// The Schedule Entry hands itself to every such node below it before any of them run.
public interface IUsesScheduleEntry
{
    void SetScheduleEntry(ScheduleEntryModifier entry);

    // The Schedule Entry above this node, or null if it isn't under one.
    ScheduleEntryModifier GetScheduleEntry();
}
