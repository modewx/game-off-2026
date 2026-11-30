using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

[Serializable]
public struct FireEffectSettings {

}

public class FireEffectHandler : IEffectHandler
{
    public GameObject fireGO;

    public CharacterMovement characterMovement;
    public InputMover playerInput;
    public PlayerFall fall;
    public float runDurationMinSeconds = 0.4f;
    public float runDurationMaxSeconds = 1.2f;

    public float moveSpeedMultiplyerMin = 1.05f;
    public float moveSpeedMultiplyerMax = 1.35f;

    public bool autoTriggerRunOnMaxEffect = false;

    public float maxFireCount = 5;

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

    private Vector2 runDir; // where it last sent the player running

    private List<GameObject> Fires => fires ??= fireGO != null ? fireGO.GetGameObjectsInImmediateChildren() : new List<GameObject>();

    public bool Exited => exitedFire;

    private bool Stunned => fall != null && fall.Stunned;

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
        playerInput.EnableControls(true, this);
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


            // a fall's stun stops the run (Stun zeroes it); it picks a way again the moment the stun ends
            if (Stunned) runTimerSeconds = runDurationSeconds;
            else if (runTimerSeconds >= runDurationSeconds)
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
                runDir = moveVec;
                characterMovement.running = true;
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

            characterMovement.SetSpeed(prevMoveSpeed * SpeedMult(fireToTurn));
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
        playerInput.EnableControls(false, this);
        characterMovement.running = true;
        characterMovement.SetSpeed(prevMoveSpeed * moveSpeedMultiplyerMin);
        // characterObject.GetComponent<
    }

    private float SpeedMult(int fireToTurn) =>
        moveSpeedMultiplyerMin + (moveSpeedMultiplyerMax - moveSpeedMultiplyerMin) / ((Fires.Count - 1) / 1.0f) * fireToTurn;

    // rewind: the handler at one time, its random choices included; lit has a bit per fire that's on
    public struct State : IEquatable<State>
    {
        public EffectData data;
        public float prevMoveSpeed, runTimer, runDuration, total;
        public bool exited, triggeredRun;
        public int turnedOn, lit;
        public List<int> order; // made at Start, never edited after
        public Vector2 runDir;

        public bool Equals(State o) => data.Equals(o.data) && prevMoveSpeed == o.prevMoveSpeed && runTimer == o.runTimer
            && runDuration == o.runDuration && total == o.total && exited == o.exited && triggeredRun == o.triggeredRun
            && turnedOn == o.turnedOn && lit == o.lit && order == o.order && runDir == o.runDir;
    }

    public State Save()
    {
        int lit = 0;
        for (int i = 0; i < Fires.Count; i++) if (Fires[i].activeSelf) lit |= 1 << i;
        return new State
        {
            data = effectData, prevMoveSpeed = prevMoveSpeed, runTimer = runTimerSeconds, runDuration = runDurationSeconds,
            total = totalEffectTimerSeconds, exited = exitedFire, triggeredRun = triggeredRun, turnedOn = firesTurnedOn, lit = lit,
            order = fireIndices, runDir = runDir,
        };
    }

    public void Load(State s)
    {
        effectData = s.data;
        prevMoveSpeed = s.prevMoveSpeed;
        runTimerSeconds = s.runTimer;
        runDurationSeconds = s.runDuration;
        totalEffectTimerSeconds = s.total;
        exitedFire = s.exited;
        triggeredRun = s.triggeredRun;
        firesTurnedOn = s.turnedOn;
        fireIndices = s.order ?? new List<int>();
        runDir = s.runDir;
        for (int i = 0; i < Fires.Count; i++) Fires[i].SetActive((s.lit & 1 << i) != 0);
    }

    // after a rewind: what the fire does to the player in this phase (0 no fire, 1 standing in it, 2 running from it)
    public void Show(int phase, float baseSpeed)
    {
        bool run = phase == 2 && !Stunned; // landing back in a stun, the fall holds the player still
        characterMovement.running = run;
        playerInput.EnableControls(phase != 2, this);
        characterMovement.SetSpeed(phase == 0 ? baseSpeed
            : phase == 2 ? prevMoveSpeed * moveSpeedMultiplyerMin
            : prevMoveSpeed * SpeedMult(Mathf.Max(0, firesTurnedOn - 1)));
        characterMovement.ApplyMoveDirection(run ? runDir : Vector2.zero);
    }

    // public float Rev() {}
}