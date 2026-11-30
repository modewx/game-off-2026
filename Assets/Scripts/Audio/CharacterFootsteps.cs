using FMODUnity;
using UnityEngine;

public class CharacterFootsteps : MonoBehaviour
{
    [SerializeField] EventReference step;
    [SerializeField] string walkState = "Chara_Walk";
    [Tooltip("Where each foot lands in the walk clip, as a fraction of it.")]
    [SerializeField] float[] contacts = { 0.125f, 0.625f };

    private Animator animator;
    private CharacterTime time;
    private int lastState;
    private float lastPhase;

    void Start()
    {
        animator = GetComponent<Animator>();
        time = System.Array.Find(GetComponentsInParent<CharacterTime>(), candidate => candidate.enabled);
    }

    void Update()
    {
        if (animator == null) return;
        AnimatorStateInfo clip = animator.GetCurrentAnimatorStateInfo(0);
        bool walking = clip.IsName(walkState) && (time == null || time.state == TimeState.Running);
        if (walking && clip.fullPathHash == lastState && Landed(lastPhase, clip.normalizedTime)) Sfx.Play(step, transform.position);
        lastState = clip.fullPathHash;
        lastPhase = clip.normalizedTime;
    }

    private bool Landed(float from, float to) =>
        System.Array.Exists(contacts, contact => Mathf.Floor(to - contact) > Mathf.Floor(from - contact));
}
