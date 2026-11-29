using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ConversationRunner : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    public SpeechBubble BubblePrefab => bubblePrefab;
    [SerializeField] float listenRadius = 3f;
    [Tooltip("Conversation bubbles next to the prefab's size, which idle chatter keeps.")]
    [SerializeField] float dialogueScale = 1.5f;
    [Tooltip("How long a shiny (CanReply) bubble waits for a song before the conversation goes on. The song menu stops it.")]
    [SerializeField] float replySeconds = 8f;
    [Tooltip("On: a song sung on a CanReply bubble is sung to everyone in the conversation, and works if any of them reacts to it with an On Song. Off: only to the NPC whose bubble it is.")]
    [SerializeField] bool jointListening = true;
    [Tooltip("Prefab with a KeyPrompt on its root. The root sits on top of the bubble or head, so build the icon above it. Empty: a plain Q in text.")]
    [SerializeField] KeyPrompt qPrompt;
    [Tooltip("Same as Q Prompt, for E. Empty: a plain E in text.")]
    [SerializeField] KeyPrompt ePrompt;
    [Tooltip("Space between a bubble or head and the key prompt above it.")]
    [SerializeField] float promptGap = 0.2f;
    [SerializeField] float promptSize = 4f;
    [SerializeField] Color promptColor = new(1f, 0.95f, 0.6f);

    [Tooltip("What the player took from song and journal bubbles. Rewinds and reset cycles keep it.")]
    public PlayerProgress progress = new();
    [Tooltip("Song, journal and CanReply bubbles the player saw, while their host's schedule entry lasts.")]
    public PlayerState state;
    private SeenBubble seenIn; // the conversation playing: its host, the host's rule and the cycle

    private readonly HashSet<object> heard = new(); // Conversation.HeardKey: every NPC's copy of a conversation counts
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
        state.landedAt = float.NegativeInfinity;
    }

    // ponytail: scans every NPC each frame, fine for a few dozen
    void LateUpdate()
    {
        state = state.Forget(IsStale);
        bool free = !listening && CharacterTime.World == TimeState.Running;
        var closest = free && !TryStartTriggered() && !TryAutoStart() ? Nearby().Find(npc => ConversationOf(npc) != null) : null;
        if (closest == null)
        {
            listenPrompt.Hide();
            return;
        }
        // Above the NPC's idle chatter bubble while it shows one, so the Q doesn't cover it.
        var chatter = closest.TryGetComponent<AutomaticChatter>(out var talk) ? talk.Bubble : null;
        if (chatter != null) listenPrompt.ShowAbove(chatter, promptGap);
        else listenPrompt.Show(bubblePrefab.HeadOf(closest.transform) + Vector3.up * promptGap);
    }

    public bool Listening => listening;
    public float ListenRadius => listenRadius;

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
        if (closest != null) StartConversation(ConversationOf(closest), closest);
    }

    // As if the player had pressed Q on host: time pauses, the conversation's speakers join, and once it ends it counts as
    // heard (One Shot, Set nodes waiting on it). False if a conversation is already running or time isn't running.
    public bool StartConversation(Conversation conversation, NpcSchedule host)
    {
        if (conversation == null || host == null || listening || CharacterTime.World != TimeState.Running) return false;
        StartCoroutine(Listen(conversation, SpeakersOf(conversation, host), host));
        return true;
    }

    // Until it's heard, a conversation set to Auto Starts starts by itself once its NPC is ready to interact and on screen,
    // or anywhere when all its lines show over the player.
    private bool TryAutoStart()
    {
        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsInactive.Exclude))
        {
            var conversation = ConversationOf(npc);
            if (conversation == null || !conversation.autoStarts || NpcWorld.Instance.HasHeard(conversation)) continue;
            if (!OverPlayer(conversation) && !AutomaticChatter.OnScreen(npc.transform.position)) continue;
            NpcWorld.Trace($"{npc.role} starts \"{NpcWorld.Label(conversation)}\" by itself");
            return StartConversation(conversation, npc);
        }
        return false;
    }

    // A conversation under On Player whose trigger fired, in graph order. One whose NPC must be on screen and isn't waits.
    private bool TryStartTriggered()
    {
        foreach (TriggeredConversation triggered in NpcWorld.Instance.Triggered)
        {
            if (!triggered.queued) continue;
            Conversation conversation = triggered.conversation;
            if (conversation.oneShot && NpcWorld.Instance.HasHeard(conversation))
            {
                triggered.queued = false;
                continue;
            }
            if (!NpcWorld.Instance.TryGetNpc(triggered.owner, out InternalState npc) || !npc.TryGetComponent(out NpcSchedule host)) continue;
            if (!OverPlayer(conversation) && !AutomaticChatter.OnScreen(host.transform.position)) continue;
            triggered.queued = false;
            NpcWorld.Trace($"{triggered.owner} starts \"{NpcWorld.Label(conversation)}\": its On Player fired");
            return StartConversation(conversation, host);
        }
        return false;
    }

    // Devil lines with no Above show over the player (see AnchorOf), wherever their NPC is.
    private static bool OverPlayer(Conversation conversation) =>
        conversation.lines.Count > 0 && conversation.lines.TrueForAll(line => line.speaker == Role.Devil && line.above == Role.Default);

    private List<NpcSchedule> SpeakersOf(Conversation conversation, NpcSchedule host)
    {
        var speakers = new List<NpcSchedule>();
        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsInactive.Exclude))
        {
            // Say Multi lines name their speaker's role, so those NPCs join even with a different conversation of their own.
            bool speaks = ConversationOf(npc) == conversation
                || conversation.lines.Exists(line => line.speaker == npc.role || (line.above != Role.Default && line.above == npc.role));
            if (!speaks) continue;
            // The Devil follows the player, not the conversation, so it joins from anywhere.
            if (npc.role == Role.Devil || Vector3.Distance(npc.transform.position, host.transform.position) <= listenRadius) speakers.Add(npc);
        }
        return speakers;
    }

    private static Conversation ConversationOf(NpcSchedule npc)
    {
        // The entry first: picking it can move the NPC to another entry, which it isn't ready for yet.
        if (!npc.TryGetEntry(npc.GetCurrentHour(), out var entry) || entry.conversation == null) return null;
        if (npc.TryGetComponent<InternalState>(out var state) && state.data.interactState != InteractState.ReadyToInteract) return null;
        Conversation conversation = entry.conversation;
        if (conversation.oneShot && NpcWorld.Instance.HasHeard(conversation)) return null;
        return conversation.requirements == null || NpcWorld.Instance.Holds(npc.role, conversation.requirements) ? conversation : null;
    }

    private IEnumerator Listen(Conversation conversation, List<NpcSchedule> speakers, NpcSchedule host)
    {
        CharacterTime.SetState(TimeState.Paused);
        var talking = speakers.ConvertAll(npc => npc.GetComponent<InternalState>()).FindAll(state => state != null);
        talking.ForEach(state => state.BeginInteraction());
        yield return Play(conversation, speakers, host);
        talking.ForEach(state => state.EndInteraction());
        CharacterTime.SetState(TimeState.Running);
        NpcWorld.Instance.ConversationFinished(conversation);
    }

    public IEnumerator Play(Conversation conversation, List<NpcSchedule> speakers, NpcSchedule host)
    {
        listening = true;
        string routine = host.TryGetComponent(out InternalState hostState) ? hostState.data.routine : null;
        seenIn = new SeenBubble { host = host.role, routine = routine, cycle = NpcWorld.Instance.Cycle };
        bool firstTime = heard.Add(conversation.HeardKey);
        var lines = new List<ConversationLine>();
        foreach (var line in conversation.lines)
        {
            if (!firstTime && !conversation.triggered && IsDevil(line)) continue;
            if (!IsDevil(line) && line.skippableWithAction != SkipAction.DefaultSkip)
                Debug.LogWarning($"\"{line.text}\" in {conversation.name}: Skippable With Action only works on Devil lines, so it's skipped as usual.", conversation);
            if (line.Applies) lines.Add(TurnOffIfAnswered(TurnOffIfTaken(line), speakers));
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
                if (IsDevil(line) && anchor.TryGetComponent<CharacterTime>(out var devilTime) && !devils.Contains(devilTime))
                    devils.Add(devilTime);
                var turn = turns.Find(t => t.anchor == anchor);
                if (turn == null) turns.Add(turn = new Turn { anchor = anchor });
                turn.lines.Add(line);
            }
            bool devilSpeaks = group.Exists(IsDevil);
            bool holds = devilSpeaks; // a CanReply line waits Reply Seconds for the song, then the conversation goes on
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
                    var devilTurn = turns.Find(t => !t.Waiting && IsDevil(t.Current));
                    menu.Open(ListenersOf(listener, speakers), devilTurn?.Current.text);
                    float opened = Time.unscaledTime;
                    while (menu.IsOpen) yield return null;
                    // The menu stops the clock on the step's lines, so a wrong song doesn't lose the reply to the timer.
                    float away = Time.unscaledTime - opened;
                    stepStart += away;
                    turns.ForEach(t => t.shownAt += away);
                    if (menu.Sang && NpcWorld.Instance.TryGetNpc(reply.speaker, out InternalState answeredBy))
                        answeredBy.data = answeredBy.data.Answered(reply.text);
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
                ShowTimers(turns, bubbles, devilSpeaks, conversation);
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

    // Open Inventory and On Select Song only hold the step while it has a CanReply bubble to sing to, and Absorb Bubble
    // while it has a song or journal bubble to take: once answered or taken, a replay shows it as a plain line, and Space
    // has to skip them.
    private static bool DevilAsksAction(List<Turn> turns)
    {
        bool canReply = ReplyTurn(turns) != null;
        bool canTake = turns.Exists(t => t.lines.Exists(IsAbsorbable));
        return turns.Exists(t => !t.Waiting && IsDevil(t.Current) && SkipOf(t.Current) switch
        {
            SkipAction.DefaultSkip => false,
            SkipAction.AbsorbBubble => canTake,
            SkipAction.OpenInventory or SkipAction.OnSelectSong => canReply,
            _ => true,
        });
    }

    private static bool DevilAllows(List<Turn> turns, SkipAction action) =>
        turns.Exists(t => !t.Waiting && IsDevil(t.Current) && SkipOf(t.Current) == action);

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
        if (!IsAbsorbable(turn.Current) && turn.Current.type != BubbleType.CanReply) return;
        SeenBubble seen = seenIn;
        seen.type = turn.Current.type;
        seen.speaker = turn.Current.speaker;
        seen.key = PlayerProgress.KeyOf(turn.Current);
        state = state.Saw(seen);
    }

    private float LineSeconds(ConversationLine line, Conversation conversation) =>
        line.type == BubbleType.CanReply ? replySeconds : line.seconds > 0f ? line.seconds : conversation.secondsSpeaking;

    // Each speaker's bar fills over its showing line's seconds. A Devil step waits for the player, so it has none.
    private void ShowTimers(List<Turn> turns, Dictionary<Transform, SpeechBubble> bubbles, bool devilSpeaks, Conversation conversation)
    {
        foreach (var turn in turns)
            if (!turn.Waiting && bubbles.TryGetValue(turn.anchor, out var bubble))
                bubble.SetTimer(devilSpeaks ? -1f : (Time.unscaledTime - turn.shownAt) / LineSeconds(turn.Current, conversation));
    }

    private void ShowLine(ConversationLine line, Transform anchor, Dictionary<Transform, SpeechBubble> bubbles)
    {
        if (!anchor.gameObject.activeSelf) anchor.gameObject.SetActive(true);
        if (!bubbles.TryGetValue(anchor, out var bubble))
        {
            bubbles[anchor] = bubble = Instantiate(bubblePrefab);
            bubble.Grow(dialogueScale);
        }
        bubble.gameObject.SetActive(true);
        bubble.Show(line);
        bubble.PlaceAbove(anchor);
    }

    private static void SetMuted(List<NpcSchedule> npcs, bool muted)
    {
        foreach (var npc in npcs)
            if (npc.TryGetComponent<AutomaticChatter>(out var chatter)) chatter.Muted = muted;
    }

    // The one whose CanReply bubble it is, then with Joint Listening everyone else in the conversation.
    private List<NpcSchedule> ListenersOf(NpcSchedule replying, List<NpcSchedule> speakers)
    {
        var listeners = new List<NpcSchedule> { replying };
        if (jointListening) listeners.AddRange(speakers.FindAll(npc => npc != replying));
        return listeners;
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
            prompt.ShowAbove(bubbles[anchor], promptGap);
        }
    }

    // A CanReply line already answered with the right song shows as a plain line when heard again.
    // so does one of an NPC with rules when every song its listeners react to was already sung or banned
    private ConversationLine TurnOffIfAnswered(ConversationLine line, List<NpcSchedule> speakers)
    {
        if (line.type != BubbleType.CanReply) return line;
        bool answered = NpcWorld.Instance.TryGetNpc(line.speaker, out InternalState npc) && npc.data.HasAnswered(line.text);
        NpcSchedule replying = speakers.Find(s => s.role == line.speaker);
        bool songLeft = replying == null || !replying.followsRules
            || NpcWorld.Instance.CanStillReply(ListenersOf(replying, speakers).ConvertAll(s => s.role));
        if (!answered && songLeft) return line;
        if (!answered) NpcWorld.Trace($"\"{line.text}\" isn't CanReply: every song its listeners react to was already sung or banned");
        line.type = BubbleType.Basic;
        return line;
    }

    // a reset cycle forgets the last fall. devil: its lines show again as if new. journal: taken bubbles are song and journal bubbles again
    public void NewCycle(bool devil, bool journal)
    {
        state.landedAt = float.NegativeInfinity;
        if (devil) heard.Clear();
        if (journal) progress = new PlayerProgress();
    }

    // A song or journal bubble already taken shows as a plain line. A hard reset will clear progress, so it's back.
    private ConversationLine TurnOffIfTaken(ConversationLine line)
    {
        if (IsAbsorbable(line) && progress.Has(line)) line.type = BubbleType.Basic;
        return line;
    }

    // Song and journal bubbles seen but not taken, or (replies) CanReply bubbles seen but not answered.
    public int Missed(bool replies) => state.seen == null ? 0 : state.seen.FindAll(seen => replies
        ? seen.type == BubbleType.CanReply && !(NpcWorld.Instance.TryGetNpc(seen.speaker, out InternalState npc) && npc.data.HasAnswered(seen.key))
        : seen.type != BubbleType.CanReply && !progress.Has(seen.type, seen.key)).Count;

    // A seen bubble is forgotten once its host's schedule entry is over: it can't be found again.
    private static bool IsStale(SeenBubble seen)
    {
        if (seen.cycle != NpcWorld.Instance.Cycle) return true; // a reset cycle forgets everything seen
        // An NPC without rules keeps an empty routine, so it lasts the cycle, and so does one without an InternalState.
        return NpcWorld.Instance.TryGetNpc(seen.host, out InternalState npc) && npc.data.routine != seen.routine;
    }

    private static bool IsAbsorbable(ConversationLine line) => line.type is BubbleType.Journal or BubbleType.Song;

    // said by the Devil, or shown as the Devil's bubble: it holds the step and is skipped with its action
    private static bool IsDevil(ConversationLine line) => line.speaker == Role.Devil || line.type == BubbleType.Devil;

    // a devil journal or song bubble left at Default Skip is taken with Q, so Space can't skip it uncollected
    private static SkipAction SkipOf(ConversationLine line) =>
        line.skippableWithAction == SkipAction.DefaultSkip && IsAbsorbable(line) ? SkipAction.AbsorbBubble : line.skippableWithAction;

    private Transform AnchorOf(ConversationLine line, List<NpcSchedule> speakers)
    {
        bool devil = line.speaker == Role.Devil;
        if (devil && line.above == Role.Default) return transform;
        var who = devil ? line.above : line.speaker;
        var speaker = speakers.Find(s => s.role == who);
        if (speaker != null) return speaker.transform;
        Debug.LogWarning($"No nearby NPC with role {who} for line \"{line.text}\"");
        return transform;
    }

    private void Collect(ConversationLine line)
    {
        if (line.type == BubbleType.Song && line.song == null) Debug.LogWarning($"Song line \"{line.text}\" has no Song asset assigned");
        else progress.Take(line);
    }
}
