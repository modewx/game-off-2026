using System.Collections.Generic;
using UnityEngine;

// runs the scripted events the rules start, each frame in real time. made the first time one starts
public class ScriptedEvents : MonoBehaviour
{
    private static ScriptedEvents s_Instance;
    private readonly List<ScriptedEventRun> m_Runs = new();

    public static ScriptedEventRun Run(ScriptedEvent scripted, Role owner)
    {
        if (s_Instance == null) s_Instance = new GameObject(nameof(ScriptedEvents)).AddComponent<ScriptedEvents>();
        var run = new ScriptedEventRun { scriptedEvent = scripted, owner = owner };
        s_Instance.m_Runs.Add(run);
        scripted.OnStart(run);
        return run;
    }

    void Update()
    {
        // a copy: an event may start another
        foreach (ScriptedEventRun run in m_Runs.ToArray())
        {
            run.deltaTime = Time.unscaledDeltaTime;
            run.elapsed += run.deltaTime;
            run.status = run.scriptedEvent.OnUpdate(run);
            if (run.status == EventStatus.Running) continue;
            m_Runs.Remove(run);
            NpcWorld.Trace($"{run.owner}'s scripted event {run.scriptedEvent.name} ended: {run.status}");
            run.scriptedEvent.OnEnd(run);
        }
    }
}
