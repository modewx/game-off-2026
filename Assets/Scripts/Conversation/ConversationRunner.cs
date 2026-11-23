using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ConversationRunner : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    [SerializeField] NpcSchedule devil;
    [SerializeField] float listenRadius = 3f;
    [Tooltip("Prefab with a KeyPrompt on its root. The root sits on top of the bubble or head, so build the icon above it. Empty: a plain Q in text.")]
    [SerializeField] KeyPrompt qPrompt;
    [Tooltip("Same as Q Prompt, for E. Empty: a plain E in text.")]
    [SerializeField] KeyPrompt ePrompt;
    [Tooltip("Space between a bubble or head and the key prompt above it.")]
    [SerializeField] float promptGap = 0.2f;
    [SerializeField] float promptSize = 4f;
    [SerializeField] Color promptColor = new(1f, 0.95f, 0.6f);

    public List<string> journal = new();
    public List<Song> songs = new();

    private readonly HashSet<Conversation> heard = new();
    private readonly HashSet<(Role, string)> answered = new();
    private bool listening;
    private bool absorbPressed;
    private bool interactPressed;
    private bool spacePressed;
    private SongMenu menu;
    private KeyPrompt listenPrompt;
    private readonly Dictionary<Transform, KeyPrompt> absorbPrompts = new();
    private readonly Dictionary<Transform, KeyPrompt> replyPrompts = new();

    void Awake()
    {
        menu = GetComponent<SongMenu>();
        listenPrompt = KeyPrompt.Create(qPrompt, "Q", promptSize, promptColor);
    }

    // ponytail: scans every NPC each frame, fine for a few dozen
    void LateUpdate()
    {
        var closest = !listening && CharacterTime.World == TimeState.Running ? Nearby().Find(npc => ConversationOf(npc) != null) : null;
        if (closest == null)
        {
            listenPrompt.Hide();
            return;
        }
        // Above the NPC's idle chatter bubble while it shows one, so the Q doesn't cover it.
        var chatter = closest.TryGetComponent<AutomaticChatter>(out var talk) ? talk.Bubble : null;
        var below = chatter != null ? chatter.Top : bubblePrefab.HeadOf(closest.transform);
        listenPrompt.Show(below + Vector3.up * promptGap);
    }

    public bool Listening => listening;

    public void OnListenAbsorb(InputValue value)
    {
        if (!value.isPressed) return;
        if (listening) absorbPressed = true;
        else if (CharacterTime.World == TimeState.Running) TryStartListening();
    }

    // While listening, E absorbs like Q (or skips a Devil line set to Open Inventory), or opens the song menu on a CanReply line.
    public void OnInteract(InputValue value)
    {
        if (value.isPressed && listening) interactPressed = true;
    }

    public void OnAdvance(InputValue value)
    {
        if (value.isPressed && listening) spacePressed = true;
    }

    public List<NpcSchedule> Nearby()
    {
        var nearby = new List<NpcSchedule>();
        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsSortMode.None))
            if (Distance(npc) <= listenRadius) nearby.Add(npc);
        nearby.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
        return nearby;
    }

    public bool CanListen() => Nearby().Exists(npc => ConversationOf(npc) != null);

    private float Distance(NpcSchedule npc) => Vector3.Distance(npc.transform.position, transform.position);

    private void TryStartListening()
    {
        var closest = Nearby().Find(npc => ConversationOf(npc) != null);
        if (closest == null) return;

        var conversation = ConversationOf(closest);
        var speakers = new List<NpcSchedule>();
        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsSortMode.None))
        {
            // Say Multi lines name their speaker's role, so those NPCs join even with a different conversation of their own.
            bool speaks = ConversationOf(npc) == conversation || conversation.lines.Exists(line => line.speaker == npc.role);
            if (!speaks) continue;
            if (Vector3.Distance(npc.transform.position, closest.transform.position) <= listenRadius) speakers.Add(npc);
        }
        //no seguro si remover
        if (devil != null && !speakers.Contains(devil)) speakers.Add(devil);

        StartCoroutine(Listen(conversation, speakers));
    }

    private static Conversation ConversationOf(NpcSchedule npc)
    {
        if (npc.TryGetComponent<InternalState>(out var state) && state.data.interactState != InteractState.ReadyToInteract) return null;
        return npc.TryGetEntry(npc.GetCurrentHour(), out var entry) ? entry.conversation : null;
    }

    private IEnumerator Listen(Conversation conversation, List<NpcSchedule> speakers)
    {
        CharacterTime.SetState(TimeState.Paused);
        var talking = speakers.ConvertAll(npc => npc.GetComponent<InternalState>()).FindAll(state => state != null);
        talking.ForEach(state => state.BeginInteraction());
        yield return Play(conversation, speakers);
        talking.ForEach(state => state.EndInteraction());
        CharacterTime.SetState(TimeState.Running);
    }

    public IEnumerator Play(Conversation conversation, List<NpcSchedule> speakers)
    {
        listening = true;
        bool firstTime = heard.Add(conversation);
        var lines = new List<ConversationLine>();
        foreach (var line in conversation.lines)
        {
            if (!firstTime && line.type == BubbleType.Devil) continue;
            if (line.type != BubbleType.Devil && line.skippableWithAction != SkipAction.DefaultSkip)
                Debug.LogWarning($"\"{line.text}\" in {conversation.name}: Skippable With Action only works on Devil lines, so it's skipped as usual.", conversation);
            if (line.Applies) lines.Add(TurnOffIfAnswered(line));
            else NpcWorld.Trace($"Skips \"{line.text}\": the When around its Say doesn't hold");
        }
        var hidden = speakers.FindAll(npc => !npc.gameObject.activeSelf);
        var bubbles = new Dictionary<Transform, SpeechBubble>();
        SetMuted(speakers, true);

        for (int i = 0; i < lines.Count;)
        {
            var group = new List<ConversationLine> { lines[i++] };
            while (i < lines.Count && lines[i].step == group[0].step) group.Add(lines[i++]);

            var devils = new List<CharacterTime>();
            var shown = new List<ConversationLine>();
            // A speaker with several lines in this step says them in turn in its bubble; the others' bubbles stay up meanwhile.
            var turns = new List<Turn>();
            foreach (var bubble in bubbles.Values) bubble.gameObject.SetActive(false);
            foreach (var line in group)
            {
                var anchor = AnchorOf(line, speakers);
                if (line.type == BubbleType.Devil && anchor.TryGetComponent<CharacterTime>(out var devilTime) && !devils.Contains(devilTime))
                    devils.Add(devilTime);
                var turn = turns.Find(t => t.anchor == anchor);
                if (turn == null) turns.Add(turn = new Turn { anchor = anchor });
                turn.lines.Add(line);
            }
            bool devilSpeaks = group.Exists(line => line.type == BubbleType.Devil);
            bool holds = devilSpeaks || group.Exists(line => line.type == BubbleType.CanReply);
            CharacterTime.SetState(devilSpeaks ? TimeState.Frozen : TimeState.Paused, devils.ToArray());

            float stepStart = Time.unscaledTime;
            bool took = false; // a song or journal bubble was taken in this step
            absorbPressed = interactPressed = spacePressed = false;
            while (true)
            {
                float now = Time.unscaledTime;
                // Space advances any step, except past a Devil line that asks for another action or past a song or journal bubble.
                if (spacePressed)
                {
                    spacePressed = false;
                    bool blocked = devilSpeaks ? DevilAsksAction(turns) : shown.Exists(IsAbsorbable);
                    if (!blocked && !Advance(turns, bubbles, shown)) break;
                }
                // Other steps move on by themselves: each line stays up for its seconds (Seconds Speaking when 0).
                foreach (var turn in turns)
                {
                    if (turn.Waiting ? now - stepStart >= turn.lines[0].delaySeconds
                        : !holds && turn.HasMore && now - turn.shownAt >= LineSeconds(turn.Current, conversation))
                        ShowNext(turn, bubbles, shown);
                }
                if (!holds && turns.TrueForAll(t => !t.Waiting && !t.HasMore && now - t.shownAt >= LineSeconds(t.Current, conversation)))
                    break;

                // Q (or E) on a step with a song or journal bubble takes it and advances like Space; once taken, it keeps
                // advancing that step. In a step with a Devil line, only the showing Devil line decides: Absorb Bubble lets Q
                // do this, Open Inventory lets E skip it (opening the menu on a CanReply line), and On Select Song waits for the song.
                var replyTo = ReplyTurn(turns);
                if (interactPressed && replyTo != null && CanReply(turns, devilSpeaks) && replyTo.anchor.TryGetComponent<NpcSchedule>(out var listener))
                {
                    var reply = replyTo.Current;
                    if (DevilAllows(turns, SkipAction.OpenInventory)) Advance(turns, bubbles, shown);
                    HidePrompts();
                    menu.Open(listener);
                    while (menu.IsOpen) yield return null;
                    if (menu.Sang) answered.Add((reply.speaker, reply.text));
                    absorbPressed = interactPressed = spacePressed = false;
                    if (menu.Sang && !Advance(turns, bubbles, shown)) break;
                    continue;
                }

                bool absorb = devilSpeaks
                    ? absorbPressed && DevilAllows(turns, SkipAction.AbsorbBubble)
                    : (absorbPressed || interactPressed) && (took || shown.Exists(IsAbsorbable));
                if (absorb)
                {
                    var taking = shown.FindAll(IsAbsorbable);
                    taking.ForEach(Collect);
                    shown.RemoveAll(IsAbsorbable);
                    took |= taking.Count > 0;
                    if (!Advance(turns, bubbles, shown)) break;
                }
                else if (devilSpeaks && interactPressed && DevilAllows(turns, SkipAction.OpenInventory))
                {
                    if (!Advance(turns, bubbles, shown)) break;
                }
                absorbPressed = interactPressed = false;
                ShowPrompts(turns, devilSpeaks, shown, bubbles);
                yield return null;
            }
        }

        HidePrompts();

        foreach (var bubble in bubbles.Values) Destroy(bubble.gameObject);
        foreach (var npc in hidden) npc.gameObject.SetActive(false);
        SetMuted(speakers, false);
        listening = false;
    }

    // One speaker's lines within a step, said in turn in its bubble.
    private sealed class Turn
    {
        public Transform anchor;
        public readonly List<ConversationLine> lines = new();
        public int index = -1; // -1: its first line is still waiting for its Delay Seconds
        public float shownAt;

        public bool Waiting => index < 0;
        public bool HasMore => index >= 0 && index + 1 < lines.Count;
        public ConversationLine Current => lines[index];
    }

    private static bool DevilAsksAction(List<Turn> turns) =>
        turns.Exists(t => !t.Waiting && t.Current.type == BubbleType.Devil && t.Current.skippableWithAction != SkipAction.DefaultSkip);

    private static bool DevilAllows(List<Turn> turns, SkipAction action) =>
        turns.Exists(t => !t.Waiting && t.Current.type == BubbleType.Devil && t.Current.skippableWithAction == action);

    // Shows lines still waiting for their delay, else the next line of each speaker that has more. False when nothing is left.
    private bool Advance(List<Turn> turns, Dictionary<Transform, SpeechBubble> bubbles, List<ConversationLine> shown)
    {
        var next = turns.FindAll(t => t.Waiting);
        if (next.Count == 0) next = turns.FindAll(t => t.HasMore);
        next.ForEach(t => ShowNext(t, bubbles, shown));
        return next.Count > 0;
    }

    private void ShowNext(Turn turn, Dictionary<Transform, SpeechBubble> bubbles, List<ConversationLine> shown)
    {
        turn.index++;
        ShowLine(turn.Current, turn.anchor, bubbles);
        shown.Add(turn.Current);
        turn.shownAt = Time.unscaledTime;
    }

    private static float LineSeconds(ConversationLine line, Conversation conversation) =>
        line.seconds > 0f ? line.seconds : conversation.secondsSpeaking;

    private void ShowLine(ConversationLine line, Transform anchor, Dictionary<Transform, SpeechBubble> bubbles)
    {
        if (!anchor.gameObject.activeSelf) anchor.gameObject.SetActive(true);
        if (!bubbles.TryGetValue(anchor, out var bubble))
            bubbles[anchor] = bubble = Instantiate(bubblePrefab);
        bubble.gameObject.SetActive(true);
        bubble.Show(line);
        LayoutBubbles(bubbles);
    }

    // Each bubble sits just above its speaker's head. Lower ones on screen keep their place, the rest move up until
    // they stop overlapping, and any bubble past the edge of the screen is pushed back in.
    private void LayoutBubbles(Dictionary<Transform, SpeechBubble> bubbles)
    {
        var cam = Camera.main;
        var up = cam.transform.up;
        var anchors = new List<Transform>();
        foreach (var (anchor, bubble) in bubbles)
            if (bubble.gameObject.activeSelf) anchors.Add(anchor);
        anchors.Sort((a, b) => cam.WorldToScreenPoint(bubblePrefab.HeadOf(a)).y.CompareTo(cam.WorldToScreenPoint(bubblePrefab.HeadOf(b)).y));

        var placed = new List<Rect>();
        foreach (var anchor in anchors)
        {
            var bubble = bubbles[anchor];
            float height = bubble.WorldHeight;
            bubble.PlaceAbove(anchor);
            var rect = bubble.ScreenRect(cam);
            if (rect.height <= 0f || cam.WorldToScreenPoint(bubble.transform.position).z <= 0f) continue;
            for (int tries = 0; tries < 8; tries++)
            {
                int hit = placed.FindIndex(r => r.Overlaps(rect));
                if (hit < 0) break;
                bubble.transform.position += up * ((placed[hit].yMax - rect.yMin + 4f) * height / rect.height);
                rect = bubble.ScreenRect(cam);
            }
            float dx = Mathf.Max(0f, -rect.xMin) - Mathf.Max(0f, rect.xMax - Screen.width);
            float dy = Mathf.Max(0f, -rect.yMin) - Mathf.Max(0f, rect.yMax - Screen.height);
            bubble.transform.position += (cam.transform.right * dx + up * dy) * (height / rect.height);
            placed.Add(bubble.ScreenRect(cam));
        }
    }

    private static void SetMuted(List<NpcSchedule> npcs, bool muted)
    {
        foreach (var npc in npcs)
            if (npc.TryGetComponent<AutomaticChatter>(out var chatter)) chatter.Muted = muted;
    }

    private static Turn ReplyTurn(List<Turn> turns) =>
        turns.Find(t => !t.Waiting && t.Current.type == BubbleType.CanReply && t.anchor.TryGetComponent<NpcSchedule>(out _));

    private static bool CanReply(List<Turn> turns, bool devilSpeaks) =>
        !devilSpeaks || DevilAllows(turns, SkipAction.OpenInventory) || DevilAllows(turns, SkipAction.OnSelectSong);

    // Q above each song or journal bubble while Q would take it, E above the CanReply bubble while E would open the menu.
    private void ShowPrompts(List<Turn> turns, bool devilSpeaks, List<ConversationLine> shown, Dictionary<Transform, SpeechBubble> bubbles)
    {
        bool canAbsorb = devilSpeaks ? DevilAllows(turns, SkipAction.AbsorbBubble) : shown.Exists(IsAbsorbable);
        var reply = CanReply(turns, devilSpeaks) ? ReplyTurn(turns) : null;
        Place(absorbPrompts, qPrompt, "Q", canAbsorb ? turns.FindAll(t => !t.Waiting && IsAbsorbable(t.Current)).ConvertAll(t => t.anchor) : new List<Transform>(), bubbles);
        Place(replyPrompts, ePrompt, "E", reply != null ? new List<Transform> { reply.anchor } : new List<Transform>(), bubbles);
    }

    private void HidePrompts()
    {
        Place(absorbPrompts, qPrompt, "Q", new List<Transform>(), null);
        Place(replyPrompts, ePrompt, "E", new List<Transform>(), null);
    }

    private void Place(Dictionary<Transform, KeyPrompt> prompts, KeyPrompt prefab, string key, List<Transform> above, Dictionary<Transform, SpeechBubble> bubbles)
    {
        foreach (var anchor in above)
            if (!prompts.ContainsKey(anchor)) prompts[anchor] = KeyPrompt.Create(prefab, key, promptSize, promptColor);
        foreach (var (anchor, prompt) in prompts)
        {
            if (!above.Contains(anchor))
            {
                prompt.Hide();
                continue;
            }
            prompt.Show(bubbles[anchor].Top + Camera.main.transform.up * promptGap);
        }
    }

    // A CanReply line already answered with the right song shows as a plain line when heard again.
    private ConversationLine TurnOffIfAnswered(ConversationLine line)
    {
        if (line.type == BubbleType.CanReply && answered.Contains((line.speaker, line.text))) line.type = BubbleType.Basic;
        return line;
    }

    private static bool IsAbsorbable(ConversationLine line) => line.type is BubbleType.Journal or BubbleType.Song;

    private Transform AnchorOf(ConversationLine line, List<NpcSchedule> speakers)
    {
        if (line.speaker == Role.Devil) return transform;
        var speaker = speakers.Find(s => s.role == line.speaker);
        if (speaker != null) return speaker.transform;
        if (line.speaker != Role.Devil) Debug.LogWarning($"No nearby NPC with role {line.speaker} for line \"{line.text}\"");
        return transform;
    }

    private void Collect(ConversationLine line)
    {
        if (line.type == BubbleType.Journal)
        {
            if (!journal.Contains(line.text)) journal.Add(line.text);
        }
        else if (line.song == null)
        {
            Debug.LogWarning($"Song line \"{line.text}\" has no Song asset assigned");
        }
        else if (!songs.Contains(line.song))
        {
            songs.Add(line.song);
        }
    }
}
