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
    public float interval;
    public List<AutomaticLine> lines;
    // Times the lines are said through; -1 (or 0, as in phases saved before this existed) says them forever.
    public int loopTimes;
    // Waits for the NPC to come into the camera's view before the first line.
    public bool playWhenFirstOnScreen;
}

[RequireComponent(typeof(NpcSchedule))]
public class AutomaticChatter : MonoBehaviour
{
    [SerializeField] SpeechBubble bubblePrefab;
    [SerializeField] float defaultSeconds = 3f;
    [SerializeField] Vector3 bubbleOffset = new(0f, 2f, 0f);

    public bool Muted { get; set; }

    private NpcSchedule schedule;
    private CharacterTime time;
    private InternalState state;
    private SpeechBubble bubble;
    private List<AutomaticLine> lines;
    private int index;
    private bool speaking;
    private bool dirty;
    private float timeLeft;
    private bool started;
    private int timesSaid;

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

    void LateUpdate()
    {
        if (Muted || TalkingOnSchedule())
        {
            Hide();
            return;
        }

        if (lines != null && index >= lines.Count)
        {
            index = 0;
            dirty = true;
        }
        if (IsRunning()) Tick();

        if (!speaking || lines == null || lines.Count == 0)
        {
            Hide();
            return;
        }

        if (bubble == null)
        {
            bubble = Instantiate(bubblePrefab);
            dirty = true;
        }
        if (dirty)
        {
            bubble.Show(new ConversationLine { text = lines[index].text });
            dirty = false;
        }
        bubble.transform.position = transform.position + bubbleOffset;
    }

    private void Tick()
    {
        if (!schedule.TryGetAutomaticPhase(out var current) || current.lines == null || current.lines.Count == 0)
        {
            lines = null;
            speaking = false;
            return;
        }
        if (current.lines != lines)
        {
            lines = current.lines;
            started = false;
            speaking = false;
            timesSaid = 0;
        }
        if (!started)
        {
            if (current.playWhenFirstOnScreen && !OnScreen()) return;
            started = true;
            SayFrom(0);
            return;
        }
        if (Done(current)) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft > 0f) return;

        if (!speaking) SayFrom(0);
        else if (index + 1 < lines.Count) SayFrom(index + 1);
        else
        {
            timesSaid++;
            if (Done(current)) speaking = false;
            else if (current.interval > 0f)
            {
                speaking = false;
                timeLeft = current.interval;
            }
            else SayFrom(0);
        }
    }

    private bool Done(AutomaticConversation current) => current.loopTimes > 0 && timesSaid >= current.loopTimes;

    private bool OnScreen()
    {
        Camera camera = Camera.main;
        if (camera == null) return true;
        Vector3 view = camera.WorldToViewportPoint(transform.position);
        return view.z > 0f && view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f;
    }

    private void SayFrom(int line)
    {
        index = line;
        speaking = true;
        dirty = true;
        timeLeft = lines[index].seconds > 0f ? lines[index].seconds : defaultSeconds;
    }

    private bool IsRunning() => (time != null ? time.state : CharacterTime.World) == TimeState.Running;

    private bool TalkingOnSchedule() => state != null && state.data.navigationState == NavigationState.Talking;

    private void Hide()
    {
        if (bubble != null) Destroy(bubble.gameObject);
        bubble = null;
    }
}
