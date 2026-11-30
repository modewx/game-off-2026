using UnityEngine;

public class InternalState : MonoBehaviour
{
    [SerializeField]
    public InternalStateData data;

    public void NotifySongWorked() => ReactToSong(SongReaction.Worked);

    public void NotifySongFailed() => ReactToSong(SongReaction.Failed);

    private void ReactToSong(SongReaction reaction)
    {
        data.songReaction = reaction;
        data.songReactionAt = AdvancingClock.Instance.Seconds;
    }

    private NavigationState m_StateBeforeInteraction;

    // Talking while the player interacts (song menu, listening); back to what it was afterwards.
    // read from the state, not a flag, so a rewind into or out of a conversation can't leave it stuck
    public void BeginInteraction()
    {
        if (data.navigationState == NavigationState.Talking) return;
        m_StateBeforeInteraction = data.navigationState;
        data.navigationState = NavigationState.Talking;
    }

    public void EndInteraction()
    {
        if (data.navigationState != NavigationState.Talking) return;
        data.navigationState = m_StateBeforeInteraction != NavigationState.NoValue ? m_StateBeforeInteraction : NavigationState.Idle;
    }


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
