using UnityEngine;

public class InternalState : MonoBehaviour
{
    [SerializeField]
    public InternalStateData data;

    public event System.Action<Song> SongWorked;

    public event System.Action<Song> SongFailed;

    public void NotifySongWorked(Song song) => SongWorked?.Invoke(song);

    public void NotifySongFailed(Song song) => SongFailed?.Invoke(song);

    private bool m_Interacting;
    private NavigationState m_StateBeforeInteraction;

    // Talking while the player interacts (song menu, listening); back to what it was afterwards.
    public void BeginInteraction()
    {
        if (m_Interacting) return;
        m_Interacting = true;
        m_StateBeforeInteraction = data.navigationState;
        data.navigationState = NavigationState.Talking;
    }

    public void EndInteraction()
    {
        if (!m_Interacting) return;
        m_Interacting = false;
        if (data.navigationState == NavigationState.Talking) data.navigationState = m_StateBeforeInteraction;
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
