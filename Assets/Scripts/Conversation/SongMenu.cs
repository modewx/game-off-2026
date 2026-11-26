using System.Collections.Generic;
using FMODUnity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class SongMenu : MonoBehaviour
{
    [SerializeField] UIDocument document;
    [SerializeField] int coherence = 3;
    [Tooltip("Behind the Devil's line shown at the top of the menu.")]
    [SerializeField] Color devilColor = new(0.6f, 0.2f, 0.8f);
    [SerializeField] string failSound = "event:/SFX/Characters/Jester/Laugh";

    private ConversationRunner runner;
    private readonly List<NpcSchedule> listeners = new();
    private bool lost;
    private bool paused;
    private Song failedSong;
    private int startCoherence;
    private CharacterEffects playerEffects;
    private readonly HashSet<(Role, Song)> sung = new(); // only for NPCs without an InternalState

    public bool IsOpen { get; private set; }
    public bool Sang { get; private set; }
    public int Coherence => coherence;

    void Start()
    {
        runner = GetComponent<ConversationRunner>();
        startCoherence = coherence;
        playerEffects = GetComponentInChildren<CharacterEffects>();
        document.rootVisualElement.style.display = DisplayStyle.None;
    }

    public void OnInteract(InputValue value)
    {
        if (value.isPressed && IsOpen && !lost) Close();
    }

    public void OnPause(InputValue value)
    {
        if (!value.isPressed || lost) return;
        if (paused) Close();
        else if (!IsOpen && !runner.Listening && CharacterTime.World == TimeState.Running)
        {
            paused = true;
            CharacterTime.SetState(TimeState.Frozen);
            Open((NpcSchedule)null);
        }
    }

    public void Open(NpcSchedule npc, string devilLine = null) => Open(npc != null ? new[] { npc } : null, devilLine);

    // The song is sung to every listener at once and works if any of them reacts to it. No listeners shows the menu to
    // look at only: songs can't be picked. The Devil's line, if any, shows at the top, since the menu covers its bubble.
    public void Open(IReadOnlyList<NpcSchedule> to, string devilLine = null)
    {
        listeners.Clear();
        if (to != null) listeners.AddRange(to);
        Sang = false;
        IsOpen = true;

        var root = ResetRoot();
        root.style.flexDirection = FlexDirection.Column;
        if (!string.IsNullOrWhiteSpace(devilLine))
        {
            var hint = Text(devilLine, 26);
            hint.style.backgroundColor = devilColor;
            hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            hint.style.paddingTop = hint.style.paddingBottom = 14;
            hint.style.marginBottom = 0;
            root.Add(hint);
        }
        var columns = new VisualElement();
        columns.style.flexDirection = FlexDirection.Row;
        columns.style.flexGrow = 1;
        root.Add(columns);

        var left = Column($"Journal (Coherence: {coherence})");
        foreach (var note in runner.journal) left.Add(Text(note, 18));

        var right = Column("Songs");
        foreach (var song in runner.songs)
        {
            bool canSing = listeners.Count > 0;
            bool invalid = canSing && IsInvalid(song);
            bool done = canSing && AlreadySung(song);
            var button = new Button(() => Choose(song)) { text = invalid ? $"{song.name} (invalidated)" : done ? $"{song.name} (already sung)" : song.name };
            button.SetEnabled(canSing && !invalid && !done);
            button.style.fontSize = 18;
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.marginBottom = 8;
            right.Add(button);
        }

        columns.Add(left);
        columns.Add(right);
    }

    // Invalidated by any listener, e.g. sung in front of the one who banned it.
    private bool IsInvalid(Song song) => listeners.Exists(npc => NpcWorld.Instance.IsSongInvalid(song, npc.role));

    private bool AlreadySung(Song song) => listeners.Exists(npc => AlreadySung(npc, song));

    // A song that worked can be sung to that NPC again once it follows another entry.
    private bool AlreadySung(NpcSchedule npc, Song song) =>
        npc.TryGetComponent(out InternalState state) ? state.data.HeardIn(song, state.data.routine) : sung.Contains((npc.role, song));

    private void Choose(Song song)
    {
        if (listeners.Count == 0 || IsInvalid(song) || AlreadySung(song)) return;
        if (Advances(song))
        {
            failedSong = null;
            Sang = true;
            Close();
            return;
        }

        failedSong = song;
        coherence--;
        lost = coherence <= 0;
        if (!string.IsNullOrEmpty(failSound)) RuntimeManager.PlayOneShot(failSound, transform.position);
        if (playerEffects != null) playerEffects.LoseCoherence(coherence, startCoherence);
        if (lost) ShowMessage("You got caught.");
        else Close();
    }

    private void Remember(NpcSchedule npc, Song song)
    {
        if (npc.TryGetComponent(out InternalState state)) state.data = state.data.Heard(song);
        else sung.Add((npc.role, song));
    }

    // NpcWorld.PlaySong remembers the song on the NPCs with rules that reacted; the others are remembered here.
    private bool Advances(Song song)
    {
        List<Role> withRules = listeners.FindAll(npc => npc.followsRules).ConvertAll(npc => npc.role);
        bool advanced = withRules.Count > 0 && NpcWorld.Instance.PlaySong(song, withRules) > 0;
        foreach (NpcSchedule npc in listeners)
        {
            if (npc.followsRules || !npc.TryGetEntry(npc.GetCurrentHour(), out var entry) || song != entry.advanceSong) continue;
            npc.phase = Mathf.Max(npc.phase, entry.minPhase + 1);
            Remember(npc, song);
            advanced = true;
        }
        return advanced;
    }

    private void ShowMessage(string message)
    {
        var root = ResetRoot();
        root.style.flexDirection = FlexDirection.Column;
        root.style.justifyContent = Justify.Center;
        root.style.alignItems = Align.Center;
        root.Add(Text(message, 36));
    }

    private void Close()
    {
        document.rootVisualElement.style.display = DisplayStyle.None;
        IsOpen = false;
        if (failedSong != null)
        {
            foreach (NpcSchedule npc in listeners)
                if (npc != null && npc.TryGetComponent(out InternalState state)) state.NotifySongFailed(failedSong);
            failedSong = null;
        }
        if (!paused) return;
        paused = false;
        CharacterTime.SetState(TimeState.Running);
    }

    private VisualElement ResetRoot()
    {
        var root = document.rootVisualElement;
        root.Clear();
        root.style.display = DisplayStyle.Flex;
        root.style.flexGrow = 1;
        root.style.justifyContent = Justify.FlexStart;
        root.style.alignItems = Align.Stretch;
        root.style.backgroundColor = new Color(0f, 0f, 0f, 0.85f);
        return root;
    }

    private VisualElement Column(string title)
    {
        var column = new VisualElement();
        column.style.width = Length.Percent(50);
        column.style.paddingLeft = 30;
        column.style.paddingRight = 30;
        column.style.paddingTop = 30;
        column.Add(Text(title, 28));
        return column;
    }

    private Label Text(string content, int size)
    {
        var label = new Label(content);
        label.style.color = Color.white;
        label.style.fontSize = size;
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.marginBottom = 10;
        return label;
    }
}
