using UnityEngine;

public class CharacterAnimation : MonoBehaviour
{
    [SerializeField] StateAnimationSet animationSet;
    [Header("Facing")]
    [SerializeField] bool artFacesRight = true;
    [SerializeField] float turnSeconds = 0.15f;
    [SerializeField] float minTurnSpeed = 0.2f;
    [SerializeField] float minLookOffset = 0.15f;
    [SerializeField] float turnDelay = 0.25f;
    [Tooltip("Moved farther than this in one frame: it was placed there (the Devil, a teleport), so it faces its way at once.")]
    [SerializeField] float teleportDistance = 1f;

    private Animator animator;
    private CharacterTime time;
    private InternalState state;
    private StateAnimation current;
    private float timer;
    private CharacterEffects effects;
    private StateReaction reaction;
    private float reactionTimer;
    private Transform body;
    private float bodyWidth;
    private Vector3 lastPosition;
    private float facing = 1f;
    private float wantedFor;
    private float flip;

    void Start()
    {
        animator = GetComponent<Animator>();
        effects = GetComponent<CharacterEffects>();
        time = System.Array.Find(GetComponentsInParent<CharacterTime>(), candidate => candidate.enabled);
        state = GetComponentInParent<InternalState>();
        if (animator != null && animator.isActiveAndEnabled) animator.Play(0, 0, Random.value); // the Devil's is off

        body = transform.Find("Main");
        if (body != null) bodyWidth = Mathf.Abs(body.localScale.x);
        lastPosition = transform.position;
        flip = artFacesRight ? facing : -facing;
    }

    void Update()
    {
        bool frozen = time != null && time.state == TimeState.Frozen;
        Animate(frozen);
        React(frozen);
        Face(frozen);
    }

    private void Animate(bool frozen)
    {
        if (animator == null || !animator.isActiveAndEnabled) return; // the Devil's is off: no triggers to a stopped animator
        animator.speed = frozen ? 0f : current != null ? current.speed : 1f;
        if (frozen || state == null || animationSet == null) return;

        StateAnimation next = animationSet.Find(state.data);
        if (next != current)
        {
            if (current != null) animator.ResetTrigger(current.trigger);
            current = next;
            if (current == null) return;
            timer = Random.value * current.intervalSeconds;
            animator.SetTrigger(current.trigger);
            return;
        }

        if (current == null || current.intervalSeconds <= 0f) return;
        timer += Time.deltaTime;
        if (timer < current.intervalSeconds) return;
        timer = 0f;
        animator.SetTrigger(current.trigger);
    }

    private void React(bool frozen)
    {
        if (frozen || effects == null || state == null || animationSet == null) return;

        StateReaction next = animationSet.FindReaction(state.data);
        if (next != reaction)
        {
            reaction = next;
            reactionTimer = -Random.value;
            if (reaction != null) effects.React(reaction);
            return;
        }

        if (reaction == null || reaction.intervalSeconds <= 0f) return;
        reactionTimer += Time.deltaTime;
        if (reactionTimer < reaction.intervalSeconds) return;
        reactionTimer = -Random.value;
        effects.React(reaction);
    }

    private void Face(bool frozen)
    {
        Vector3 position = transform.position;
        Vector3 moved = position - lastPosition;
        lastPosition = position;
        if (body == null || frozen || Time.deltaTime <= 0f) return;

        Vector3 velocity = moved / Time.deltaTime;
        bool walking = (state == null || state.data.navigationState is NavigationState.Walking or NavigationState.Running)
                       && velocity.sqrMagnitude > minTurnSpeed * minTurnSpeed;
        bool teleported = moved.sqrMagnitude > teleportDistance * teleportDistance;
        // the Devil follows the player, not a conversation, so wherever it's put it looks at them
        bool watches = state != null && state.data.characterRole == Role.Devil;
        bool talking = state != null && (watches || state.data.navigationState == NavigationState.Talking) && Player.Body != null;
        Vector3 direction = Vector3.zero;
        if (walking) direction = velocity;
        else if (!watches && TryGetPartners(position, out Vector3 partners)) direction = partners - position;
        else if (talking) direction = Player.Body.position - position;

        // the side on screen: the camera's right, not world or Main Character x, which run diagonally under its 135 turn
        Camera camera = Camera.main;
        float side = camera != null ? Vector3.Dot(direction, camera.transform.right) : 0f;
        bool clear = Mathf.Abs(side) > (walking ? minTurnSpeed : minLookOffset);
        if (clear && Mathf.Sign(side) != facing)
        {
            wantedFor += Time.deltaTime;
            if (walking || teleported || wantedFor >= turnDelay) facing = Mathf.Sign(side);
        }
        else wantedFor = 0f;

        // mirrored by scale, not turned: Main stays at 180, the side the shader's normals (0, 0, NormalSign) light
        float target = artFacesRight ? facing : -facing;
        flip = teleported ? target : Mathf.MoveTowards(flip, target, Time.deltaTime * 2f / turnSeconds);
        Vector3 scale = body.localScale;
        scale.x = bodyWidth * flip;
        body.localScale = scale;
    }

    private bool TryGetPartners(Vector3 position, out Vector3 center)
    {
        center = Vector3.zero;
        if (state == null || state.data.characterRole == Role.Default) return false;
        Role role = state.data.characterRole;
        if (!NpcWorld.Instance.TryGetFollowed(role, out ScheduleEntry entry)) return false;

        int count = 0;
        foreach (Role other in NpcWorld.OtherSpeakers(entry.conversation, role))
        {
            if (!NpcWorld.Instance.TryGetNpc(other, out InternalState npc)) continue;
            Vector3 theirs = npc.transform.position;
            if (Vector3.Distance(theirs, position) > NpcWorld.MeetingRadius) continue;
            center += theirs;
            count++;
        }
        if (count == 0) return false;
        center /= count;
        return true;
    }
}
