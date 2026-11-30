using System;
using System.Collections.Generic;
using UnityEngine;

public class EffectTimer
{
    public float duration;
    public float currentTimerSeconds;
}

public class EffectApplier : MonoBehaviour, IRewindable
{
    private GameObject fireParent;

    private Dictionary<EffectType, EffectData> registry = new();

    private Dictionary<EffectType, EffectTimer> timers = new();

    private Dictionary<EffectType, IEffectHandler> effectHandlers;

    // effects counting down; each was a coroutine, now ticked in Update so a rewind can put it back
    private readonly HashSet<EffectType> running = new();
    private FireEffectHandler fire;
    private CharacterMovement movement;
    private float baseSpeed;
    private int shownPhase; // what the player's movement shows: 0 no fire, 1 standing in it, 2 running from it
    private readonly Track<EffectState> m_History = new();
    private int m_Epoch;


    // How long the effect lasts now, in seconds grows when player is in
    public float Strength(EffectType type) =>
        timers.TryGetValue(type, out EffectTimer timer) && timer.currentTimerSeconds <= timer.duration ? timer.duration : 0f;

    // 0 while the player stands in it (and before it ever started); after they leave, the seconds since.
    public float TimeRunning(EffectType type) =>
        timers.TryGetValue(type, out EffectTimer timer) && timer.currentTimerSeconds > Time.deltaTime ? timer.currentTimerSeconds : 0f;

    void Awake()
    {
        fireParent = transform.Find("Fires")?.gameObject;
        movement = GetComponent<CharacterMovement>();
        baseSpeed = movement != null ? movement.moveSpeed : 0f;
        fire = new FireEffectHandler() { fireGO = fireParent, characterMovement = movement, playerInput = GetComponent<InputMover>(), fall = GetComponent<PlayerFall>() };
        effectHandlers = new Dictionary<EffectType, IEffectHandler>()
        {
            {EffectType.Fire, fire}
        };
    }

    void Update()
    {
        // rewinding: the restored values show; paused or frozen (a conversation, the song menu): it waits with the world
        if (CharacterTime.World != TimeState.Running) return;
        if (m_Epoch != Rewind.Epoch)
        {
            m_Epoch = Rewind.Epoch;
            ShowPhase();
        }

        foreach (var effectData in registry.Values)
        {
            var timer = timers[effectData.type];
            timer.currentTimerSeconds = 0.0f;
            timer.duration = Math.Clamp( timer.duration + effectData.timeAccumulationPerSecond * Time.deltaTime, effectData.minDuration, effectData.maxDuration);
        }

        // what each effect's coroutine did per frame, until its time runs out
        foreach (EffectType type in new List<EffectType>(running))
        {
            EffectTimer timer = timers[type];
            timer.currentTimerSeconds += Time.deltaTime;
            effectHandlers[type].Update(timer);
            if (timer.currentTimerSeconds <= timer.duration) continue;
            effectHandlers[type].End();
            running.Remove(type);
            shownPhase = 0;
        }
    }

    public void ApplyEffectStart(EffectData effectData)
    {
        if (CharacterTime.World == TimeState.Rewinding) return; // a restored position passing a zone isn't stepping in it
        registry[effectData.type] = effectData;
        bool exists = timers.TryGetValue(effectData.type, out EffectTimer timer);
        if (!exists)
        {
            timer = new EffectTimer() { duration = effectData.minDuration, currentTimerSeconds = 0.0f };
            timers[effectData.type] = timer;
            Begin(effectData);
        }
        else if (timer.currentTimerSeconds > timer.duration)
        {
            timer.duration = effectData.minDuration;
            Begin(effectData);
        }
        timer.currentTimerSeconds = 0.0f;
    }

    public void ApplyEffectExit(EffectData effectData)
    {
        if (CharacterTime.World == TimeState.Rewinding) return;
        registry.Remove(effectData.type);
        // only a burning player runs from it: leaving a zone after a rewind put the fire out does nothing
        if (!running.Contains(effectData.type)) return;
        effectHandlers[effectData.type].ExitEffectArea();
        shownPhase = 2;
    }

    private void Begin(EffectData effectData)
    {
        effectHandlers[effectData.type].Start(effectData);
        running.Add(effectData.type);
        shownPhase = 1;
    }

    private int Phase => !running.Contains(EffectType.Fire) ? 0 : fire.Exited ? 2 : 1;

    // after a rewind, the player's speed, controls and auto-run follow the restored fire; set once on release, never while
    // scrubbing, where toggling controls would drop keys let go meanwhile
    private void ShowPhase()
    {
        int phase = Phase;
        if (phase == 0 && shownPhase == 0) return;
        fire.Show(phase, baseSpeed);
        shownPhase = phase;
    }

    // rewind: the fire at one time
    private struct EffectState : IEquatable<EffectState>
    {
        public bool burning, inArea, hasTimer;
        public EffectData area;
        public float duration, current;
        public FireEffectHandler.State fire;

        public bool Equals(EffectState o) => burning == o.burning && inArea == o.inArea && hasTimer == o.hasTimer
            && duration == o.duration && current == o.current && area.Equals(o.area) && fire.Equals(o.fire);
    }

    public void Record(float time)
    {
        bool hasTimer = timers.TryGetValue(EffectType.Fire, out EffectTimer timer);
        bool inArea = registry.TryGetValue(EffectType.Fire, out EffectData area);
        m_History.Record(time, new EffectState
        {
            burning = running.Contains(EffectType.Fire), inArea = inArea, area = area, hasTimer = hasTimer,
            duration = hasTimer ? timer.duration : 0f, current = hasTimer ? timer.currentTimerSeconds : 0f, fire = fire.Save(),
        });
    }

    // new timers every time, so play after the rewind never changes the history
    public void Restore(float time)
    {
        if (m_History.Empty) return;
        EffectState s = m_History.At(time);
        if (s.burning) running.Add(EffectType.Fire);
        else running.Remove(EffectType.Fire);
        if (s.inArea) registry[EffectType.Fire] = s.area;
        else registry.Remove(EffectType.Fire);
        if (s.hasTimer) timers[EffectType.Fire] = new EffectTimer { duration = s.duration, currentTimerSeconds = s.current };
        else timers.Remove(EffectType.Fire);
        fire.Load(s.fire);
    }

    public void Cut(float time) => m_History.Cut(time);
}
