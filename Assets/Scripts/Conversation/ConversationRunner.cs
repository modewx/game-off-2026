using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ConversationRunner : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    [SerializeField] float listenRadius = 3f;
    [SerializeField] float defaultSeconds = 2.5f;
    [SerializeField] Vector3 bubbleOffset = new(0f, 2f, 0f);

    public List<string> journal = new();
    public List<Song> songs = new();

    private bool listening;
    private bool qPressed;

    public void OnListenAbsorb(InputValue value)
    {
        if (!value.isPressed) return;
        if (listening) qPressed = true;
        else if (Time.timeScale > 0f) TryStartListening();
    }

     public void TryStartListenin2g()
    {
        Conversation conversation = null;
        var speakers = new List<NpcSchedule>();

        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsSortMode.None))
        {
            if (Vector3.Distance(npc.transform.position, transform.position) > listenRadius) continue;
            if (!npc.TryGetEntry(npc.GetCurrentHour(), out var entry) || entry.conversation == null) continue;
            if (conversation == null) conversation = entry.conversation;
            if (entry.conversation == conversation) speakers.Add(npc);
        }

        if (conversation != null) StartCoroutine(Listen(conversation, speakers));
    }

    private void TryStartListening()
    {
        Conversation conversation = null;
        var speakers = new List<NpcSchedule>();

        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsSortMode.None))
        {
            if (Vector3.Distance(npc.transform.position, transform.position) > listenRadius) continue;
            if (!npc.TryGetEntry(npc.GetCurrentHour(), out var entry) || entry.conversation == null) continue;
            if (conversation == null) conversation = entry.conversation;
            if (entry.conversation == conversation) speakers.Add(npc);
        }

        if (conversation != null) StartCoroutine(Listen(conversation, speakers));
    }

    private IEnumerator Listen(Conversation conversation, List<NpcSchedule> speakers)
    {
        listening = true;
        Time.timeScale = 0f;
        var bubble = Instantiate(bubblePrefab);

        foreach (var line in conversation.lines)
        {
            var speaker = speakers.Find(s => s.role == line.speaker);
            if (speaker == null)
            {
                Debug.LogWarning($"No nearby NPC with role {line.speaker} for line \"{line.text}\"");
                speaker = speakers[0];
            }

            bubble.transform.position = speaker.transform.position + bubbleOffset;
            bubble.Show(line);

            qPressed = false;
            float left = line.seconds > 0f ? line.seconds : defaultSeconds;
            while (left > 0f)
            {
                if (qPressed)
                {
                    qPressed = false;
                    if (line.type != BubbleType.Idle)
                    {
                        Collect(line);
                        break;
                    }
                }
                left -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        Destroy(bubble.gameObject);
        Time.timeScale = 1f;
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