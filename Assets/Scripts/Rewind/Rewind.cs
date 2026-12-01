using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// hold to go back in time: the clock, npc states, waits, triggers, heard conversations, idle chatter, the conversation
// being listened to, the player's state and everyone's position follow, sounds play back reversed, and play goes on from there.
// on Main Character, next to its PlayerInput; NpcWorld adds it when the scene has none
[DefaultExecutionOrder(-100)]
public class Rewind : MonoBehaviour
{
    public static float Now { get; private set; } // history clock: unscaled, stopped while scrubbing or in the song menu
    public static int Epoch { get; private set; } // bumped when play goes on after a rewind
    public static float RewindSpeed { get; private set; } // seconds of history per second while rewinding, else 0

    [Tooltip("Seconds of history per second, the moment it's pressed.")]
    [SerializeField, FormerlySerializedAs("speed")] float initialVelocity = 3f;
    [Tooltip("Seconds of history per second, gained per second held.")]
    [SerializeField] float acceleration = 3f;
    [Tooltip("Seconds of history per second it builds up to.")]
    [SerializeField] float maxVelocity = 12f;
    [SerializeField] float sampleSeconds = 0.1f;
    [Tooltip("On: a rewind gives back the coherence lost after the moment it goes back to. Off: lost coherence stays lost, and only rewinding to the cycle's start, which resets the cycle, refills it.")]
    [SerializeField] bool reFillCoherenceOnPartialRewind = false;

    public bool RefillsCoherence => reFillCoherenceOnPartialRewind;

    private InputAction m_Action;
    private bool m_WaitForRelease; // a rewind reached the cycle's start and reset it; holding on does nothing more
    private float m_NextSample;
    private float m_RewindSince; // unscaled time the rewind began; its speed builds from there
    private int m_Cycle = -1;
    private readonly Track<float> m_Clock = new();
    private readonly Track<int> m_Heard = new();
    private readonly Track<PlayerState> m_Player = new(); // not PlayerProgress: taking a bubble is never undone
    private readonly Dictionary<Role, Track<InternalStateData>> m_States = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Now = 0f;
        Epoch = 0;
        RewindSpeed = 0f;
    }

    // read each frame: a release message is lost when PlayerInput switches device mid-hold
    void Start() => m_Action = TryGetComponent(out PlayerInput input) && input.actions != null ? input.actions.FindAction("Rewind") : null;

    void Update()
    {
        // a destroyed character can still be listed when its OnDisable didn't run; drop it before it's touched
        CharacterTime.All.RemoveAll(character => character == null);
        AutomaticChatter.All.RemoveAll(chatter => chatter == null);
        if (m_Cycle != NpcWorld.Instance.Cycle) Restart();
        if (Player.Songs != null && Player.Songs.IsOpen) return;
        bool rewinding = CharacterTime.World == TimeState.Rewinding;
        bool held = m_Action != null && m_Action.IsPressed();
        if (!held) m_WaitForRelease = false;
        bool listening = Player.Runner != null && Player.Runner.Listening; // time is paused or frozen then, but rewinds too
        if (held && !m_WaitForRelease && (rewinding || listening || CharacterTime.World == TimeState.Running))
        {
            if (!rewinding)
            {
                CharacterTime.SetState(TimeState.Rewinding);
                m_RewindSince = Time.unscaledTime;
            }
            RewindSpeed = Velocity(Time.unscaledTime - m_RewindSince);
            Now = Mathf.Max(0f, Now - RewindSpeed * Time.unscaledDeltaTime);
            Restore(Now); // nothing ticks while scrubbing, it only shows
            if (Now > 0f) return;
            // back at the cycle's start: a reset cycle that keeps progress, which also refills coherence
            Resume();
            m_WaitForRelease = true;
            NpcWorld.Trace("rewound to the cycle's start, so it resets");
            NpcWorld.Instance.RequestReset();
            return;
        }
        RewindSpeed = 0f;
        if (rewinding) Resume();
        if (Now >= m_NextSample)
        {
            Record(Now); // what the last frame left
            m_NextSample = Now + sampleSeconds;
        }
        Now += Time.unscaledDeltaTime;
    }

    private float Velocity(float heldSeconds) => Mathf.Min(maxVelocity, initialVelocity + acceleration * heldSeconds);

    // a new cycle: rewinding stops at its start
    private void Restart()
    {
        m_Cycle = NpcWorld.Instance.Cycle;
        Now = m_NextSample = 0f;
        Cut(-1f);
    }

    private void Resume()
    {
        Cut(Now);
        foreach (CharacterTime character in CharacterTime.All) character.Resume();
        Epoch++;
        m_NextSample = Now;
        NpcWorld.Trace($"rewound to {Now:0.0}s, hour {AdvancingClock.Instance.Hour}");
        // landed in a conversation: its pause, or the Devil's freeze
        if (Player.Runner == null || !Player.Runner.ApplyTime()) CharacterTime.SetState(TimeState.Running);
    }

    private void Record(float time)
    {
        m_Clock.Record(time, AdvancingClock.Instance.Seconds);
        m_Heard.Record(time, NpcWorld.Instance.HeardCount);
        if (Player.Runner != null) m_Player.Record(time, Player.Runner.state);
        foreach (IRewindable rewindable in Rewindables) rewindable.Record(time);
        foreach ((Role role, InternalState npc) in NpcWorld.Instance.Npcs)
        {
            if (npc == null) continue;
            if (!m_States.TryGetValue(role, out var track)) m_States[role] = track = new Track<InternalStateData>();
            track.Record(time, npc.data);
        }
    }

    // waits, triggers, idle chatter, positions, sounds, the conversation and the player's effects: each keeps its own history
    private static IEnumerable<IRewindable> Rewindables
    {
        get
        {
            var all = NpcWorld.Instance.Rewindables.Concat(AutomaticChatter.All).Concat(CharacterTime.All).Append(Sfx.Log);
            if (Player.Runner != null) all = all.Append(Player.Runner);
            return Player.Effects != null ? all.Append(Player.Effects) : all;
        }
    }

    private void Restore(float time)
    {
        if (!m_Clock.Empty) AdvancingClock.Instance.Seconds = m_Clock.At(time);
        if (!m_Heard.Empty) NpcWorld.Instance.ForgetHeardAfter(m_Heard.At(time));
        if (!m_Player.Empty && Player.Runner != null)
        {
            PlayerState restored = m_Player.At(time);
            if (!reFillCoherenceOnPartialRewind) restored.coherence = Player.Runner.state.coherence; // lost coherence stays lost
            Player.Runner.state = restored;
        }
        foreach ((Role role, Track<InternalStateData> track) in m_States)
            if (!track.Empty && NpcWorld.Instance.TryGetNpc(role, out InternalState npc) && npc != null) npc.data = track.At(time);
        foreach (IRewindable rewindable in Rewindables) rewindable.Restore(time);
    }

    private void Cut(float time)
    {
        m_Clock.Cut(time);
        m_Heard.Cut(time);
        m_Player.Cut(time);
        foreach (Track<InternalStateData> track in m_States.Values) track.Cut(time);
        foreach (IRewindable rewindable in Rewindables) rewindable.Cut(time);
    }
}
