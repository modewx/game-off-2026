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
    // A Say Auto's Mode: how it joins the NPC's other chatter.
    public AutoSayMode mode;
    public ChatterStart start;
}

[RequireComponent(typeof(NpcSchedule))]
public class AutomaticChatter : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    [SerializeField] float defaultSeconds = 3f;

    public bool Muted { get; set; }

    private sealed class Playback
    {
        public AutomaticConversation phase;
        public AutoSayMode mode;
        public string routine;   // a song's chatter: the entry the NPC was on when it heard the song
        public Playback resumes; // what a Reply goes back to; null is the chain
        public int frame;        // when the song was heard
        public Playback after;   // an Insert After waits for this to end the pass it's in
        public int afterPass;
        public bool finishing;   // left the chain, or the previous entry's: said to the end of its pass, then dropped
        public bool started;
        public bool speaking;
        public bool dirty;
        public int index;
        public int timesSaid;
        public float timeLeft;

        public List<AutomaticLine> Lines => phase.lines;
        public bool Done => phase.loopTimes > 0 && timesSaid >= phase.loopTimes;
        public bool MidPass => started && speaking && !Done && Lines != null && Lines.Count > 0;

        public void Reset(AutomaticConversation next)
        {
            phase = next;
            started = speaking = false;
            index = timesSaid = 0;
            timeLeft = 0f;
        }

        public void FinishPass()
        {
            finishing = true;
            phase.loopTimes = timesSaid + 1;
        }
    }

    private NpcSchedule schedule;
    private CharacterTime time;
    private InternalState state;
    private SpeechBubble bubble;
    public SpeechBubble Bubble => bubble;
    private List<Playback> chain = new(); // the scheduled chatter: each said to its last loop, then the next
    private readonly List<List<AutomaticLine>> chainLines = new(); // the Say Autos it was built from, in order
    private string chainRoutine;
    private string cutRoutine; // an entry whose chain cut what was said before it, song chatter included
    private Playback song;     // from a Say Auto under On Song; said before the chain
    private Playback shown;
    private int cycle;         // the NpcWorld.Cycle it last saw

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
        if (mode == AutoSayMode.Default) mode = AutoSayMode.Reply;
        var next = new Playback { mode = mode, routine = Routine, frame = Time.frameCount };
        next.Reset(phase);
        switch (mode)
        {
            case AutoSayMode.Reply:
                next.phase.loopTimes = Mathf.Max(1, next.phase.loopTimes);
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
                next.after = Lasting();
                if (next.after != null) next.afterPass = next.after.timesSaid;
                break;
            default:
                // Counts as the chain ending, for Set nodes waiting on it.
                foreach (Playback p in chain) NpcWorld.Instance.ChatterFinished(p.Lines);
                break;
        }
        song = next;
    }

    // What's said under any Replies: a song's Replace or Insert After, else the chain.
    private Playback Lasting()
    {
        Playback p = song;
        while (p != null && p.mode == AutoSayMode.Reply) p = p.resumes;
        return p ?? ChainCurrent();
    }

    void LateUpdate()
    {
        if (cycle != NpcWorld.Instance.Cycle)
        {
            cycle = NpcWorld.Instance.Cycle;
            if (NpcWorld.Instance.Resets(schedule.role)) Forget();
        }
        if (Muted || TalkingOnSchedule())
        {
            Hide();
            return;
        }
        if (IsRunning()) Tick();

        Playback current = Current();
        if (current == null || !current.speaking || current.Lines == null || current.Lines.Count == 0)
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
        bubble.PlaceAbove(transform);
    }

    private void Tick()
    {
        UpdateChain();
        while (song != null && Ended(song))
        {
            NpcWorld.Trace($"{name} {song.mode} chatter {(song.Done ? "ended" : "interrupted")} \"{song.Lines[0].text}\"");
            song = song.resumes;
        }
        Playback current = Current();
        if (current != null) Advance(current);
        chain.RemoveAll(p => p.finishing && p.Done);
    }

    // Song chatter goes first; an Insert After waits for what it went after to end the pass it was in.
    private Playback Current()
    {
        if (song == null) return ChainCurrent();
        if (song.after != null)
        {
            if (song.after.MidPass && song.after.timesSaid == song.afterPass) return song.after;
            if (chain.Contains(song.after)) NpcWorld.Instance.ChatterFinished(song.after.Lines);
            song.after = null;
        }
        return song;
    }

    private Playback ChainCurrent() => chain.Find(p => !p.Done && p.Lines != null && p.Lines.Count > 0);

    // A Reply ends after its loops, a Replace or Insert After when the NPC moves to another entry; and song chatter from
    // before an entry whose chain cut what was said before it.
    private bool Ended(Playback p)
    {
        string routine = Routine;
        return (p.mode == AutoSayMode.Reply ? p.Done : routine != p.routine)
               || (cutRoutine != null && cutRoutine == routine && p.routine != routine);
    }

    // Rebuilt when the NPC's chatter changes. Chatter still in it carries on where it was. When the entry changes, the
    // chatter being said takes the place NpcWorld gives what came before, finishing its pass. Otherwise one whose When
    // stopped holding finishes its pass if it's being said, unless it's a Default one or a Replace just joined.
    private void UpdateChain()
    {
        string routine = Routine;
        bool newEntry = routine != chainRoutine;
        chainRoutine = routine;

        int beforeIndex = -1;
        List<AutomaticConversation> next;
        if (schedule.ChattersByRules)
            next = NpcWorld.Instance.ChatterChain(schedule.role, newEntry, out beforeIndex).ConvertAll(c => c.phase);
        else
        {
            next = new List<AutomaticConversation>();
            if (schedule.TryGetAutomaticPhase(out var phase) && phase.lines != null && phase.lines.Count > 0) next.Add(phase);
        }
        if (newEntry) cutRoutine = beforeIndex < 0 ? routine : null;
        if (!newEntry && SameLines(next)) return;

        Playback current = ChainCurrent();
        bool replaceJoined = next.Exists(p => p.mode == AutoSayMode.Replace && !chainLines.Contains(p.lines));
        var built = new List<Playback>();
        foreach (AutomaticConversation phase in next)
        {
            Playback kept = chain.Find(p => !p.finishing && p.Lines == phase.lines);
            if (kept == null)
            {
                kept = new Playback();
                kept.Reset(phase);
            }
            built.Add(kept);
        }

        for (int i = 0; i < chain.Count; i++)
        {
            Playback old = chain[i];
            if (built.Contains(old)) continue;
            bool stays = newEntry
                ? old == current && old.MidPass && beforeIndex >= 0
                : !replaceJoined && ((old.finishing && !old.Done) || (old.MidPass && old.phase.mode != AutoSayMode.Default));
            if (!stays)
            {
                if (old.started && !old.Done) NpcWorld.Instance.ChatterFinished(old.Lines);
                continue;
            }
            if (!old.finishing) old.FinishPass();
            int at = newEntry ? Mathf.Min(beforeIndex, built.Count) : PlaceAmong(built, i);
            built.Insert(at, old);
            if (newEntry)
                NpcWorld.Trace(at == 0
                    ? $"{name} finishes \"{old.Lines[0].text}\" before its new entry's chatter"
                    : $"{name} says its new entry's chatter first, then finishes \"{old.Lines[0].text}\"");
        }

        chain = built;
        chainLines.Clear();
        chainLines.AddRange(next.ConvertAll(p => p.lines));
    }

    // Before the first chatter that came after it in the old chain and is still in, so the order holds.
    private int PlaceAmong(List<Playback> built, int oldIndex)
    {
        for (int j = oldIndex + 1; j < chain.Count; j++)
        {
            int at = built.IndexOf(chain[j]);
            if (at >= 0) return at;
        }
        return built.Count;
    }

    private bool SameLines(List<AutomaticConversation> next)
    {
        if (next.Count != chainLines.Count) return false;
        for (int i = 0; i < next.Count; i++)
        {
            if (next[i].lines != chainLines[i]) return false;
        }
        return true;
    }

    private string Routine => state != null ? state.data.routine : null;

    private void Advance(Playback p)
    {
        if (p.Lines == null || p.Lines.Count == 0) return;
        if (!p.started)
        {
            if (p.phase.playWhenFirstOnScreen && !OnScreen(transform.position)) return;
            if (p.phase.start == ChatterStart.OnArrival && !Arrived()) return;
            p.started = true;
            if (chain.Contains(p)) NpcWorld.Instance.ChatterStarted(p.Lines);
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
            if (p.Done)
            {
                p.speaking = false;
                if (chain.Contains(p)) NpcWorld.Instance.ChatterFinished(p.Lines);
            }
            else if (p.phase.interval > 0f)
            {
                p.speaking = false;
                p.timeLeft = p.phase.interval;
            }
            else SayFrom(p, 0);
        }
    }

    // At the destination of the entry it follows now. An NPC without rules has no entries to walk to.
    private bool Arrived() => !schedule.followsRules || (state != null && !string.IsNullOrEmpty(state.data.routine) && state.data.arrivedOn == state.data.routine);

    public static bool OnScreen(Vector3 position)
    {
        Camera camera = Camera.main;
        if (camera == null) return true;
        Vector3 view = camera.WorldToViewportPoint(position);
        return view.z > 0f && view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f;
    }

    private void SayFrom(Playback p, int line)
    {
        p.index = line;
        p.speaking = true;
        p.dirty = true;
        p.timeLeft = p.Lines[line].seconds > 0f ? p.Lines[line].seconds : defaultSeconds;
    }

    // a reset cycle: what was being said is out of context, so the next Tick builds the chain from the new rules
    private void Forget()
    {
        chain.Clear();
        chainLines.Clear();
        chainRoutine = cutRoutine = null;
        song = null;
        Hide();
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
