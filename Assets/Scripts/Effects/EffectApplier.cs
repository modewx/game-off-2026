using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;

public class EffectTimer
{
    public float duration;
    public float currentTimerSeconds;
}

public class EffectApplier : MonoBehaviour
{
    private GameObject fireParent;

    private Dictionary<EffectType, EffectData> registry = new();

    private Dictionary<EffectType, EffectTimer> timers = new();

    private Dictionary<EffectType, IEffectHandler> effectHandlers;


    // How long the effect lasts now, in seconds grows when player is in
    public float Strength(EffectType type) =>
        timers.TryGetValue(type, out EffectTimer timer) && timer.currentTimerSeconds <= timer.duration ? timer.duration : 0f;

    // 0 while the player stands in it (and before it ever started); after they leave, the seconds since.
    public float TimeRunning(EffectType type) =>
        timers.TryGetValue(type, out EffectTimer timer) && timer.currentTimerSeconds > Time.deltaTime ? timer.currentTimerSeconds : 0f;


    // public float Strength(EffectType type) =>
    //     timers.TryGetValue(type, out EffectTimer timer) && timer.currentTimerSeconds <= timer.duration ? timer.duration : 0f;

    void Awake()
    {
        fireParent = transform.Find("Fires")?.gameObject;
        effectHandlers = new Dictionary<EffectType, IEffectHandler>()
        {
            {EffectType.Fire,  new FireEffectHandler() { fireGO =  fireParent, characterMovement = GetComponent<CharacterMovement>(), playerInput = GetComponent<InputMover>()}}
        };
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    public IEnumerator StartEffect(EffectData effectData, IEffectHandler handler)
    {

        EffectTimer timer = new EffectTimer() { duration = effectData.minDuration, currentTimerSeconds = 0.0f };
        timers.TryGetValue(effectData.type, out timer);
        handler.Start(effectData);

        while (timer.currentTimerSeconds <= timer.duration)
        {

            timer.currentTimerSeconds += Time.deltaTime;
            handler.Update(timer);
            yield return null;
        }

        handler.End();
        yield break;

    }

    // Update is called once per frame, fuck u unity
    void Update()
    {
        foreach (var effectData in registry.Values)
        {
            var timer = timers[effectData.type];
            timer.currentTimerSeconds = 0.0f;
            // if (timer.currentTimerSeconds > timer.duration) continue;
            timer.duration = Math.Clamp( timer.duration + effectData.timeAccumulationPerSecond * Time.deltaTime, effectData.minDuration, effectData.maxDuration);
        }
    }

    public void ApplyEffectStart(EffectData effectData)
    {
        // Debug.Log("----- Apply effect");
        registry[effectData.type] = effectData;
        EffectTimer timer;
        var exists = timers.TryGetValue(effectData.type, out timer);
        //fireVfx.SetActive(true);

        if (!exists)
        {
            timer = new EffectTimer() { duration = effectData.minDuration, currentTimerSeconds = 0.0f };
            timers[effectData.type] = timer;
            StartCoroutine(StartEffect(effectData, effectHandlers[effectData.type]));
        }
        else if (timer.currentTimerSeconds > timer.duration)
        {
            timer.duration = effectData.minDuration;
            timer.currentTimerSeconds = 0.0f;
            StartCoroutine(StartEffect(effectData, effectHandlers[effectData.type]));
        }
        timer.currentTimerSeconds = 0.0f;

    }

    public void ApplyEffectExit(EffectData effectData)
    {

        registry.Remove(effectData.type);
        effectHandlers[effectData.type].ExitEffectArea();
    }
}