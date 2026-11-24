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

public interface IEffectHandler
{
    void Start(EffectData effectData);
    void ExitEffectArea();
    void Update(EffectTimer timer);
    void End();
}

public class FireEffectHandler : IEffectHandler
{
    public GameObject fireGO;

    public CharacterMovement characterMovement;
    public InputMover playerInput;
    public float runDurationMinSeconds = 0.4f;
    public float runDurationMaxSeconds = 1.2f;

    public float moveSpeedMultiplyerMin = 1.05f;
    public float moveSpeedMultiplyerMax = 1.35f;

    public bool autoTriggerRunOnMaxEffect = false;
    private float prevMoveSpeed;


    private bool exitedFire;

    private float runTimerSeconds = 0.0f;

    private float runDurationSeconds;

    private float totalEffectTimerSeconds = 0.0f;

    private EffectData effectData;

    private List<GameObject> fires;

    private List<int> fireIndices = new();

    private int firesTurnedOn = 0;

    private bool triggeredRun = false;



    public FireEffectHandler()
    {
    }

    public void Start(EffectData effectData)
    {
        prevMoveSpeed = characterMovement.moveSpeed;
        runDurationSeconds = UnityEngine.Random.Range(runDurationMinSeconds, runDurationMaxSeconds);
        totalEffectTimerSeconds = 0.0f;
        firesTurnedOn = 0;
        runTimerSeconds = 0.0f;
        runTimerSeconds = runDurationSeconds;
        this.effectData = effectData;
        triggeredRun = false;

        exitedFire = false;



        fires = fireGO.GetGameObjectsInImmediateChildren();
        //  Debug.Log($"----- Fire ON {fireGO.name}, fires count {fires.Count}");
        // var index = UnityEngine.Random.Range(0, fires.Length);

        fireIndices = Enumerable.Range(0, fires.Count).ToList();

        for (int i = fires.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);
            (fireIndices[i], fireIndices[randomIndex]) = (fireIndices[randomIndex], fireIndices[i]);
        }
        firesTurnedOn = 1;
        fires[fireIndices[0]].gameObject.SetActive(true);

        // Debug.Log($" ----- Turned on {fires[fireIndices[0]].gameObject.name}, len {fires.Count}");
        // Debug.Log("")
        // fires[index].gameObject.SetActive(true);
    }

    public void End()
    {
        playerInput.EnableControls(true);
        characterMovement.moveSpeed = prevMoveSpeed;
        characterMovement.ApplyMoveDirection(Vector2.zero);

        characterMovement.running = false;
        foreach (var fire in fires)
        {
            fire.gameObject.SetActive(false);
        }
    }

    public void Update(EffectTimer timer)
    {
        totalEffectTimerSeconds += Time.deltaTime;
        if (autoTriggerRunOnMaxEffect && !triggeredRun && totalEffectTimerSeconds - Time.deltaTime > timer.duration)
        {
            ExitEffectArea();

            // var moveVec = new Vector2(UnityEngine.Random.Range(-1.0f, 1.0f), UnityEngine.Random.Range(-1.0f, 1.0f)).normalized;
            // characterMovement.ApplyMoveDirection(moveVec);
            // characterMovement.SetSpeed(prevMoveSpeed * moveSpeedMultiplyerMin);
        }
        if (exitedFire)
        {

            Vector2 moveVec;


            if (runTimerSeconds >= runDurationSeconds)
            {
                var lastPlayerMove = playerInput.GetLastNonZeroMoveDir();
                // Debug.Log($"------ Last Player Move {lastPlayerMove}");
                var prob = UnityEngine.Random.value;

                if (prob <= 0.1f || (autoTriggerRunOnMaxEffect && !triggeredRun))
                {
                    moveVec = new Vector2(UnityEngine.Random.Range(-1.0f, 1.0f), UnityEngine.Random.Range(-1.0f, 1.0f)).normalized;
                    triggeredRun = true;
                }
                else
                {
                    moveVec = lastPlayerMove;
                }
                runTimerSeconds = 0.0f;
                runDurationSeconds = UnityEngine.Random.Range(runDurationMinSeconds, runDurationMaxSeconds);
                characterMovement.ApplyMoveDirection(moveVec);
            }
            runTimerSeconds += Time.deltaTime;


            var t = (timer.duration - timer.currentTimerSeconds) / effectData.maxDuration;
            int fireToTurnOff = Mathf.FloorToInt(Mathf.Lerp((firesTurnedOn) / 1.0f, 0.0f, t));

            // Debug.Log($"-------- firesToTurnOFF {fireToTurnOff} timer.duration {timer.duration} timer.currentTimerSeconds {timer.currentTimerSeconds} timer.duration - timer.currentTimerSeconds {timer.duration - timer.currentTimerSeconds} t {t}");

            if (fireToTurnOff > 0)
            {
                fires[fireIndices[fireToTurnOff - 1]].gameObject.SetActive(false);
            }
            // for (var i = firesToTurnOff - 1; i > 0; i--)
            // {
            //     fires[fireIndices[i]].gameObject.SetActive(false);

            // }



            // characterMovement.SetSpeed(characterMovement.moveSpeed * characterMovement.runMultiplyer);
        }
        else
        {

            int fireToTurn = Mathf.FloorToInt(Mathf.Lerp(0.0f, (fires.Count - 1.0f) / 1.0f, (totalEffectTimerSeconds) / timer.duration));

            firesTurnedOn = fireToTurn + 1;

            fires[fireIndices[fireToTurn]].gameObject.SetActive(true);

            float moveSpeedMultFactor = (moveSpeedMultiplyerMax - moveSpeedMultiplyerMin) / ((fires.Count - 1) / 1.0f);

            float speedMult = moveSpeedMultiplyerMin + moveSpeedMultFactor * fireToTurn;
            characterMovement.SetSpeed(prevMoveSpeed * speedMult);
            // Debug.Log($"--------- Speed mult {speedMult}");
            // Debug.Log($"-------- firesToTurn {firesToTurn} timer.currentTimerSeconds {totalEffectTimerSeconds} {timer.duration} {totalEffectTimerSeconds / timer.duration}");

            // for (var i = 0; i < fireToTurn; i++)
            // {
            // if (!fires[fireIndices[fireToTurn]].activeSelf)
            // {
            // Debug.Log($"-------- Activating fire {i}");
            // fires[fireIndices[fireToTurn]].gameObject.SetActive(true);
            //     }
            // }

        }

    }

    public void ExitEffectArea()
    {
        exitedFire = true;
        playerInput.EnableControls(false);
        characterMovement.running = true;
        characterMovement.SetSpeed(prevMoveSpeed * moveSpeedMultiplyerMin);
        // characterObject.GetComponent<
    }
    
    // public float Rev() {}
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

    // Update is called once per frame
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