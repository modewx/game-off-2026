using System;
using FMODUnity;
using UnityEngine;

[Serializable]
public struct StepSound
{
    public StatePattern when; // empty: anyone
    public EventReference sound;
}

public class CharacterFootsteps : MonoBehaviour
{
    [Tooltip("The first one whose When matches the character's state plays, e.g. Body Type Female.")]
    [SerializeField] StepSound[] steps = new StepSound[0];
    [SerializeField] string walkState = "Chara_Walk";
    [Tooltip("Where each foot lands in the walk clip, as a fraction of it.")]
    [SerializeField] float[] contacts = { 0.125f, 0.625f };

    private Animator animator;
    private CharacterTime time;
    private InternalState state;
    private CharacterController controller;
    private int lastState;
    private float lastPhase;

    void Start()
    {
        animator = GetComponent<Animator>();
        time = Array.Find(GetComponentsInParent<CharacterTime>(), candidate => candidate.enabled);
        state = GetComponentInParent<InternalState>();
        controller = GetComponentInParent<CharacterController>();
    }

    void Update()
    {
        if (animator == null) return;
        AnimatorStateInfo clip = animator.GetCurrentAnimatorStateInfo(0);
        bool walking = clip.IsName(walkState) && (time == null || time.state == TimeState.Running);
        if (walking && clip.fullPathHash == lastState && Landed(lastPhase, clip.normalizedTime)) Step();
        lastState = clip.fullPathHash;
        lastPhase = clip.normalizedTime;
    }

    private void Step()
    {
        Vector3 feet = Feet;
        Sfx.Play(StepFor(state != null ? state.data : default), feet, Floors.Parameter, Floors.At(feet));
    }

    private EventReference StepFor(InternalStateData data) => Array.Find(steps, step => step.when.Matches(data)).sound;

    private bool Landed(float from, float to) =>
        Array.Exists(contacts, contact => Mathf.Floor(to - contact) > Mathf.Floor(from - contact));

    // the player's root floats above its controller's bottom
    private Vector3 Feet => controller != null ? controller.bounds.center + Vector3.down * controller.bounds.extents.y : Root.position;

    private Transform Root => transform.parent != null ? transform.parent : transform;
}
