using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum TimeState
{
    Running,
    Paused,
    Frozen
}

public class CharacterTime : MonoBehaviour
{
    public static readonly List<CharacterTime> All = new();
    public static TimeState World { get; private set; }

    public TimeState state;

    private NavMeshAgent agent;

    // Statics survive between plays when the editor skips domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        All.Clear();
        World = TimeState.Running;
    }

    void Awake() => agent = GetComponent<NavMeshAgent>();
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

    public static void SetState(TimeState state, params CharacterTime[] except)
    {
        World = state;
        foreach (var character in All)
            if (System.Array.IndexOf(except, character) < 0) character.state = state;
    }
}
