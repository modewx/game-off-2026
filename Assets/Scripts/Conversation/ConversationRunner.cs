using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ConversationRunner : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    [SerializeField] NpcSchedule devil;
    [SerializeField] float listenRadius = 3f;
    [SerializeField] Vector3 bubbleOffset = new(0f, 2f, 0f);

    public List<string> journal = new();
    public List<Song> songs = new();

    private readonly HashSet<Conversation> heard = new();
    private bool listening;
    private bool absorbPressed;
    private bool interactPressed;
    private bool spacePressed;

    public bool Listening => listening;

    public void OnListenAbsorb(InputValue value)
    {
        if (!value.isPressed) return;
        if (listening) absorbPressed = true;
        else if (CharacterTime.World == TimeState.Running) TryStartListening();
    }

    // While listening, E absorbs like Q (or skips a Devil line set to Open Inventory); the rest of the time it opens the song menu.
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
            if (line.Applies) lines.Add(line);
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
            CharacterTime.SetState(devilSpeaks ? TimeState.Frozen : TimeState.Paused, devils.ToArray());

            float stepStart = Time.unscaledTime;
            bool took = false; // a song or journal bubble was taken in this step
            absorbPressed = interactPressed = spacePressed = false;
            while (true)
            {
                float now = Time.unscaledTime;
                // Space advances any step; steps with a Devil line wait for it (or Q), the rest also move on by themselves.
                if (spacePressed)
                {
                    spacePressed = false;
                    if (!Advance(turns, bubbles, shown)) break;
                }
                // Other steps move on by themselves: each line stays up for its seconds (Seconds Speaking when 0).
                foreach (var turn in turns)
                {
                    if (turn.Waiting ? now - stepStart >= turn.lines[0].delaySeconds
                        : !devilSpeaks && turn.HasMore && now - turn.shownAt >= LineSeconds(turn.Current, conversation))
                        ShowNext(turn, bubbles, shown);
                }
                if (!devilSpeaks && turns.TrueForAll(t => !t.Waiting && !t.HasMore && now - t.shownAt >= LineSeconds(t.Current, conversation)))
                    break;

                // Q (or E) on a step with a song or journal bubble takes it and advances like Space; once taken, it keeps
                // advancing that step. In a step with a Devil line, only the showing Devil line decides: Absorb Bubble lets Q
                // do this, Open Inventory lets E skip it, and otherwise only Space works.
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
                yield return null;
            }
        }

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
        bubble.transform.position = anchor.position + bubbleOffset;
        bubble.Show(line);
    }

    private static void SetMuted(List<NpcSchedule> npcs, bool muted)
    {
        foreach (var npc in npcs)
            if (npc.TryGetComponent<AutomaticChatter>(out var chatter)) chatter.Muted = muted;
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
