using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

// on the web FMOD downloads its banks instead of reading them from disk, so emitters in the first scene that play on
// enable or Start ask before their event exists and stay silent (EventNotFoundException). holds them disabled until the
// banks are in, then enables them again: that replays an enable, and an emitter disabled before its Start gets that
// Start when it's enabled, so each plays once. the enable ones still log their failed first try
public class WebBankWait : MonoBehaviour
{
    private readonly List<StudioEventEmitter> held = new();

    // after the first scene's Awake and OnEnable, before its Start
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void HoldEmitters()
    {
        if (Application.platform != RuntimePlatform.WebGLPlayer || RuntimeManager.HaveAllBanksLoaded) return;
        var wait = new GameObject(nameof(WebBankWait)).AddComponent<WebBankWait>();
        foreach (var emitter in FindObjectsByType<StudioEventEmitter>())
        {
            var trigger = emitter.EventPlayTrigger;
            if (!emitter.enabled || trigger != EmitterGameEvent.ObjectStart && trigger != EmitterGameEvent.ObjectEnable) continue;
            emitter.enabled = false;
            wait.held.Add(emitter);
        }
    }

    private void Update()
    {
        if (!RuntimeManager.HaveAllBanksLoaded) return;
        foreach (var emitter in held) if (emitter != null) emitter.enabled = true;
        Debug.Log($"[FMOD] Banks loaded, started the {held.Count} emitters held back for them.");
        Destroy(gameObject);
    }
}
