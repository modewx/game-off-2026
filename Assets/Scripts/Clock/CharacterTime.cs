using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum TimeState
{
    Running,
    Paused,
    Frozen,
    Rewinding
}

public class CharacterTime : MonoBehaviour, IRewindable
{
    public static readonly List<CharacterTime> All = new();
    public static TimeState World { get; private set; }

    public TimeState state;

    private NavMeshAgent agent;
    private CharacterController controller;
    private readonly Motion motion = new(); // where it was, for Rewind

    // Statics survive between plays when the editor skips domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        All.Clear();
        World = TimeState.Running;
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        controller = GetComponent<CharacterController>();
    }
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        bool stopped = state != TimeState.Running;
        if (agent.isStopped == stopped) return;
        agent.isStopped = stopped;
        if (stopped) agent.velocity = Vector3.zero;
    }

    public void Record(float time) => motion.Record(time, transform.position);

    public void Cut(float time) => motion.Cut(time);

    public void Restore(float time)
    {
        if (motion.Empty) return;
        if (agent != null) agent.updatePosition = false; // the agent would pull it back
        transform.position = motion.At(time);
    }

    // the agent and the controller go on from where it was put back
    public void Resume()
    {
        if (agent != null && agent.isOnNavMesh) agent.Warp(transform.position);
        if (agent != null) agent.updatePosition = true;
        if (controller == null || !controller.enabled) return;
        controller.enabled = false;
        controller.enabled = true;
    }

    public static void SetState(TimeState state, params CharacterTime[] except)
    {
        World = state;
        foreach (var character in All)
            if (System.Array.IndexOf(except, character) < 0) character.state = state;
    }
}
