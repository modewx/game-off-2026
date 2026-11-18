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
    private bool qPressed;
    private bool spacePressed;

    public bool Listening => listening;

    public void OnListenAbsorb(InputValue value)
    {
        if (!value.isPressed) return;
        if (listening) qPressed = true;
        else if (CharacterTime.World == TimeState.Running) TryStartListening();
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
            if (ConversationOf(npc) != conversation) continue;
            if (Vector3.Distance(npc.transform.position, closest.transform.position) <= listenRadius) speakers.Add(npc);
        }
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
        yield return Play(conversation, speakers);
        CharacterTime.SetState(TimeState.Running);
    }

    public IEnumerator Play(Conversation conversation, List<NpcSchedule> speakers)
    {
        listening = true;
        bool firstTime = heard.Add(conversation);
        var lines = firstTime ? conversation.lines : conversation.lines.FindAll(line => line.type != BubbleType.Devil);
        var hidden = speakers.FindAll(npc => !npc.gameObject.activeSelf);
        var bubbles = new Dictionary<Transform, SpeechBubble>();
        SetMuted(speakers, true);

        for (int i = 0; i < lines.Count;)
        {
            var group = new List<ConversationLine> { lines[i++] };
            while (i < lines.Count && lines[i].simultaneous) group.Add(lines[i++]);

            var devils = new List<CharacterTime>();
            foreach (var bubble in bubbles.Values) bubble.gameObject.SetActive(false);
            foreach (var line in group)
            {
                var anchor = AnchorOf(line, speakers);
                if (!anchor.gameObject.activeSelf) anchor.gameObject.SetActive(true);
                if (line.type == BubbleType.Devil && anchor.TryGetComponent<CharacterTime>(out var devilTime)) devils.Add(devilTime);
                if (!bubbles.TryGetValue(anchor, out var bubble))
                    bubbles[anchor] = bubble = Instantiate(bubblePrefab);
                bubble.gameObject.SetActive(true);
                bubble.transform.position = anchor.position + bubbleOffset;
                bubble.Show(line);
            }
            bool devilSpeaks = group.Exists(line => line.type == BubbleType.Devil);
            CharacterTime.SetState(devilSpeaks ? TimeState.Frozen : TimeState.Paused, devils.ToArray());

            qPressed = spacePressed = false;
            while (!spacePressed)
            {
                if (qPressed && group.Exists(IsAbsorbable))
                {
                    group.FindAll(IsAbsorbable).ForEach(Collect);
                    break;
                }
                qPressed = false;
                yield return null;
            }
        }

        foreach (var bubble in bubbles.Values) Destroy(bubble.gameObject);
        foreach (var npc in hidden) npc.gameObject.SetActive(false);
        SetMuted(speakers, false);
        listening = false;
    }

    private static void SetMuted(List<NpcSchedule> npcs, bool muted)
    {
        foreach (var npc in npcs)
            if (npc.TryGetComponent<AutomaticChatter>(out var chatter)) chatter.Muted = muted;
    }

    private static bool IsAbsorbable(ConversationLine line) => line.type is BubbleType.Journal or BubbleType.Song;

    private Transform AnchorOf(ConversationLine line, List<NpcSchedule> speakers)
    {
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
