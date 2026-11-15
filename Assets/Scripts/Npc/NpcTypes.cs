using Unity.Behavior;

public enum PlaceId
{
    Chapel,
    Confessional,
    ThroneRoom
    
}

[BlackboardEnum]
public enum NpcState
{
    Routine,
    Conversing,
    Reacting
}