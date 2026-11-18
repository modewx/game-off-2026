using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ConversationRunner : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    [SerializeField] float listenRadius = 3f;
    [SerializeField] float defaultSeconds = 2.5f;
    [SerializeField] float idleBubbleSeconds = 3f;
    [SerializeField] Vector3 bubbleOffset = new(0f, 2f, 0f);

    public List<string> journal = new();
    public List<Song> songs = new();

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

    private float Distance(NpcSchedule npc) => Vector3.Distance(npc.transform.position, transform.position);

    private void TryStartListening()
    {
        var bystanders = Nearby();
        var closest = bystanders.Find(npc => ConversationOf(npc) != null);
        if (closest == null) return;

        var conversation = ConversationOf(closest);
        var speakers = new List<NpcSchedule>();
        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsSortMode.None))
        {
            if (ConversationOf(npc) != conversation) continue;
            if (Vector3.Distance(npc.transform.position, closest.transform.position) <= listenRadius) speakers.Add(npc);
        }

        bystanders.RemoveAll(speakers.Contains);
        StartCoroutine(Listen(conversation, speakers, bystanders));
    }

    private static Conversation ConversationOf(NpcSchedule npc)
    {
        return npc.TryGetEntry(npc.GetCurrentHour(), out var entry) ? entry.conversation : null;
    }

    private IEnumerator Listen(Conversation conversation, List<NpcSchedule> speakers, List<NpcSchedule> bystanders)
    {
        CharacterTime.SetState(TimeState.Paused);
        var talking = speakers.ConvertAll(npc => npc.GetComponent<InternalState>()).FindAll(state => state != null);
        talking.ForEach(state => state.BeginInteraction());
        var idleBubbles = ShowIdleBubbles(bystanders);
        yield return Play(conversation, speakers);
        HideBubbles(idleBubbles);
        talking.ForEach(state => state.EndInteraction());
        CharacterTime.SetState(TimeState.Running);
    }

    public List<SpeechBubble> ShowIdleBubbles(List<NpcSchedule> npcs)
    {
        var bubbles = new List<SpeechBubble>();
        foreach (var npc in npcs)
        {
            var bubble = Instantiate(bubblePrefab);
            bubble.transform.position = npc.transform.position + bubbleOffset;
            bubble.Show(new ConversationLine { text = npc.CurrentIdleLine() });
            bubbles.Add(bubble);
            Destroy(bubble.gameObject, idleBubbleSeconds);
        }
        return bubbles;
    }

    public void HideBubbles(List<SpeechBubble> bubbles)
    {
        foreach (var bubble in bubbles)
            if (bubble != null) Destroy(bubble.gameObject);
        bubbles.Clear();
    }

    public IEnumerator Play(Conversation conversation, List<NpcSchedule> speakers, System.Action<NpcSchedule, ConversationLine> onLine = null)
    {
        listening = true;
        var bubble = Instantiate(bubblePrefab);

        foreach (var line in conversation.lines)
        {
            var speaker = speakers.Find(s => s.role == line.speaker);
            if (speaker == null)
            {
                Debug.LogWarning($"No nearby NPC with role {line.speaker} for line \"{line.text}\"");
                speaker = speakers[0];
            }

            onLine?.Invoke(speaker, line);
            bubble.transform.position = speaker.transform.position + bubbleOffset;
            bubble.Show(line);

            qPressed = spacePressed = false;
            float left = line.type == BubbleType.Devil ? float.PositiveInfinity
                : line.seconds > 0f ? line.seconds : defaultSeconds;
            while (left > 0f && !spacePressed)
            {
                if (qPressed)
                {
                    if (line.type is BubbleType.Journal or BubbleType.Song) Collect(line);
                    break;
                }
                left -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        Destroy(bubble.gameObject);
        listening = false;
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
