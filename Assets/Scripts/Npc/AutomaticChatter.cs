using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct AutomaticLine
{
    [TextArea(1, 3)] public string text;
    public float seconds;
    public InteractState interactState;
    public Conciousness conciousness;
}

[Serializable]
public struct AutomaticConversation
{
    public int phase;
    // Pause before each loop after the first (Seconds Till Loop on Say Auto).
    public float interval;
    public List<AutomaticLine> lines;
    // Times the lines are said through; -1 (or 0, as in phases saved before this existed) says them forever.
    public int loopTimes;
    // Waits for the NPC to come into the camera's view before the first line.
    public bool playWhenFirstOnScreen;
    // When this chatter starts, it cuts off song chatter the NPC is still saying.
    public bool interruptsPrevious;
}

[RequireComponent(typeof(NpcSchedule))]
public class AutomaticChatter : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    [SerializeField] float defaultSeconds = 3f;
    [SerializeField] Vector3 bubbleOffset = new(0f, 2f, 0f);

    public bool Muted { get; set; }

    private sealed class Playback
    {
        public AutomaticConversation phase;
        public AutoSayMode mode;
        public string routine;   // a song's Replace or Insert After lasts while the NPC follows this
        public Playback resumes; // what a Reply goes back to; null is the scheduled chatter
        public int frame;        // when the song was heard
        public List<AutomaticLine> baseline; // the rules' chatter when the song was heard
        public bool started;
        public bool speaking;
        public bool dirty;
        public int index;
        public int timesSaid;
        public float timeLeft;

        public List<AutomaticLine> Lines => phase.lines;
        public bool Done => phase.loopTimes > 0 && timesSaid >= phase.loopTimes;

        public void Reset(AutomaticConversation next)
        {
            phase = next;
            started = speaking = false;
            index = timesSaid = 0;
            timeLeft = 0f;
        }
    }

    private NpcSchedule schedule;
    private CharacterTime time;
    private InternalState state;
    private SpeechBubble bubble;
    private readonly Playback scheduled = new();
    private Playback song; // from a Say Auto under On Song; said instead of the scheduled chatter
    private Playback shown;

    void Awake()
    {
        schedule = GetComponent<NpcSchedule>();
        time = GetComponent<CharacterTime>();
        state = GetComponent<InternalState>();
        if (bubblePrefab != null) return;
        Debug.LogError($"AutomaticChatter on {name} has no bubble prefab", this);
        enabled = false;
    }

    void OnDisable() => Hide();

    // A Say Auto under On Song, when the NPC hears the song.
    public void Play(AutomaticConversation phase, AutoSayMode mode)
    {
        if (phase.lines == null || phase.lines.Count == 0) return;
        var next = new Playback
        {
            mode = mode,
            routine = state != null ? state.data.routine : null,
            frame = Time.frameCount,
            baseline = schedule.TryGetAutomaticPhase(out var rules) ? rules.lines : null,
        };
        switch (mode)
        {
            case AutoSayMode.Reply:
                phase.loopTimes = Mathf.Max(1, phase.loopTimes);
                next.Reset(phase);
                // Replies to the same song come in graph order, so this one goes after those already added this frame.
                Playback last = null;
                for (Playback p = song; p != null && p.mode == AutoSayMode.Reply && p.frame == next.frame; p = p.resumes) last = p;
                if (last != null)
                {
                    next.resumes = last.resumes;
                    last.resumes = next;
                    return;
                }
                next.resumes = song;
                break;
            case AutoSayMode.InsertAfter:
                InsertAfter(Lasting(), phase, next);
                break;
            default:
                next.Reset(phase);
                break;
        }
        song = next;
    }

    // The current lines come first; one being said carries on from where it is.
    private void InsertAfter(Playback current, AutomaticConversation phase, Playback next)
    {
        if (current.Lines == null || current.Lines.Count == 0)
        {
            next.Reset(phase);
            return;
        }
        var lines = new List<AutomaticLine>(current.Lines);
        lines.AddRange(phase.lines);
        int inserted = current.Lines.Count;
        phase.lines = lines;
        next.Reset(phase);
        next.started = true;
        if (!current.speaking)
        {
            SayFrom(next, inserted);
            return;
        }
        next.speaking = true;
        next.index = current.index;
        next.timeLeft = current.timeLeft;
        if (shown == current) shown = next;
    }

    // The chatter under any Replies.
    private Playback Lasting()
    {
        Playback p = song;
        while (p != null && p.mode == AutoSayMode.Reply) p = p.resumes;
        return p ?? scheduled;
    }

    void LateUpdate()
    {
        if (Muted || TalkingOnSchedule())
        {
            Hide();
            return;
        }
        if (IsRunning()) Tick();

        Playback current = song ?? scheduled;
        if (!current.speaking || current.Lines == null || current.Lines.Count == 0)
        {
            Hide();
            return;
        }
        if (current.index >= current.Lines.Count)
        {
            current.index = 0;
            current.dirty = true;
        }
        // A line with no text (e.g. "|4.0" in Say Auto) is a pause: no bubble for its seconds.
        if (string.IsNullOrWhiteSpace(current.Lines[current.index].text))
        {
            Hide();
            return;
        }
        if (bubble == null)
        {
            bubble = Instantiate(bubblePrefab);
            shown = null;
        }
        if (current.dirty || current != shown)
        {
            bubble.Show(new ConversationLine { text = current.Lines[current.index].text });
            current.dirty = false;
            shown = current;
        }
        bubble.transform.position = transform.position + bubbleOffset;
    }

    private void Tick()
    {
        UpdateScheduled();
        while (song != null && Ended(song))
        {
            NpcWorld.Trace($"{name} {song.mode} chatter {(song.Done ? "ended" : "interrupted")} \"{song.Lines[0].text}\"");
            song = song.resumes;
        }
        Advance(song ?? scheduled);
    }

    // Also cut off when the rules give the NPC new chatter that interrupts, e.g. as its next schedule entry starts.
    private bool Ended(Playback p) =>
        (p.mode == AutoSayMode.Reply ? p.Done : state != null && state.data.routine != p.routine)
        || (scheduled.phase.interruptsPrevious && scheduled.Lines != null && scheduled.Lines != p.baseline);

    // Paused while a song's chatter is said, so a Reply goes back to it where it was.
    private void UpdateScheduled()
    {
        if (!schedule.TryGetAutomaticPhase(out var current) || current.lines == null || current.lines.Count == 0)
            current = default;
        if (current.lines != scheduled.Lines) scheduled.Reset(current);
        else scheduled.phase = current;
    }

    private void Advance(Playback p)
    {
        if (p.Lines == null || p.Lines.Count == 0) return;
        if (!p.started)
        {
            if (p.phase.playWhenFirstOnScreen && !OnScreen()) return;
            p.started = true;
            SayFrom(p, 0);
            return;
        }
        if (p.Done) return;

        p.timeLeft -= Time.deltaTime;
        if (p.timeLeft > 0f) return;

        if (!p.speaking) SayFrom(p, 0);
        else if (p.index + 1 < p.Lines.Count) SayFrom(p, p.index + 1);
        else
        {
            p.timesSaid++;
            if (p.Done) p.speaking = false;
            else if (p.phase.interval > 0f)
            {
                p.speaking = false;
                p.timeLeft = p.phase.interval;
            }
            else SayFrom(p, 0);
        }
    }

    private bool OnScreen()
    {
        Camera camera = Camera.main;
        if (camera == null) return true;
        Vector3 view = camera.WorldToViewportPoint(transform.position);
        return view.z > 0f && view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f;
    }

    private void SayFrom(Playback p, int line)
    {
        p.index = line;
        p.speaking = true;
        p.dirty = true;
        p.timeLeft = p.Lines[line].seconds > 0f ? p.Lines[line].seconds : defaultSeconds;
    }

    private bool IsRunning() => (time != null ? time.state : CharacterTime.World) == TimeState.Running;

    private bool TalkingOnSchedule() => state != null && state.data.navigationState == NavigationState.Talking;

    private void Hide()
    {
        if (bubble != null) Destroy(bubble.gameObject);
        bubble = null;
        shown = null;
    }
}
