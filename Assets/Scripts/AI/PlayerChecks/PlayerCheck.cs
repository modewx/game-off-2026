using UnityEngine;

// Something about the player as a number, for When Player and On Player: a distance, how much fire, coherence.
// Yes/no checks give 1 or 0. Make one by subclassing this, then create its asset.
public abstract class PlayerCheck : ScriptableObject
{
    // target: the NPC or place the node measures from (its Who or At); null when there's none.
    public abstract float Measure(Transform target);

    // false when what it measures doesn't go back with a rewind (the journal): an On Player on it isn't un-fired
    public virtual bool Rewinds => true;
}

// The player, found through its ConversationRunner on Main Character.
public static class Player
{
    private static ConversationRunner s_Runner;
    private static EffectApplier s_Effects;
    private static SongMenu s_Songs;
    private static PlayerFall s_Fall;
    private static Rewind s_Rewind;
    private static ChatterRange s_ChatterRange;
    private static Transform s_Body;

    public static ConversationRunner Runner => s_Runner != null ? s_Runner : s_Runner = Object.FindAnyObjectByType<ConversationRunner>();
    public static Transform Transform => Runner != null ? Runner.transform : null;
    // where the player shows: the Jester sprite sits well off the controller's root; the root when a scene has no Jester
    public static Transform Body => s_Body != null ? s_Body : s_Body = Transform == null ? null
        : Transform.Find("2DCharacter_Template_Jester") is Transform jester ? jester : Transform;
    public static EffectApplier Effects => s_Effects != null ? s_Effects : s_Effects = Runner != null ? Runner.GetComponent<EffectApplier>() : null;
    public static SongMenu Songs => s_Songs != null ? s_Songs : s_Songs = Runner != null ? Runner.GetComponent<SongMenu>() : null;
    public static PlayerFall Fall => s_Fall != null ? s_Fall : s_Fall = Runner != null ? Runner.GetComponent<PlayerFall>() : null;
    public static Rewind Rewind => s_Rewind != null ? s_Rewind : s_Rewind = Runner != null ? Runner.GetComponent<Rewind>() : null;
    public static ChatterRange ChatterRange => s_ChatterRange != null ? s_ChatterRange : s_ChatterRange = Runner != null ? Runner.GetComponent<ChatterRange>() : null;
}

// A When Player or On Player: its check's measure, from Who or At, compared to a value.
public class PlayerCondition
{
    public PlayerCheck check;
    public NumberCompare compare;
    public float value;
    public GameObject at; // measured from here instead of Who

    public bool Holds(Transform who) => check != null && compare.Holds(check.Measure(at != null ? at.transform : who), value);

    public override string ToString() => $"player {(check != null ? check.name : "(no check)")} {compare} {value}" + (at != null ? $" at {at.name}" : "");
}
