using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class SongMenu : MonoBehaviour
{
    [SerializeField] UIDocument document;
    [SerializeField] int coherence = 3;
    [Tooltip("Behind the Devil's line shown at the top of the menu.")]
    [SerializeField] Color devilColor = new(0.6f, 0.2f, 0.8f);

    private ConversationRunner runner;
    private NpcSchedule target;
    private bool lost;
    private bool paused;
    private readonly HashSet<(Role, Song)> sung = new();

    public bool IsOpen { get; private set; }
    public bool Sang { get; private set; }
    public int Coherence => coherence;

    void Start()
    {
        runner = GetComponent<ConversationRunner>();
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
            CharacterTime.SetState(TimeState.Paused);
            Open(null);
        }
    }

    // A null npc shows the menu to look at only: songs can't be picked. The Devil's line, if any, shows at the top,
    // since the menu covers its bubble.
    public void Open(NpcSchedule npc, string devilLine = null)
    {
        target = npc;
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
            bool invalid = target != null && IsInvalid(song);
            bool done = target != null && AlreadySung(song);
            var button = new Button(() => Choose(song)) { text = invalid ? $"{song.name} (invalidated)" : done ? $"{song.name} (already sung)" : song.name };
            button.SetEnabled(target != null && !invalid && !done);
            button.style.fontSize = 18;
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.marginBottom = 8;
            right.Add(button);
        }

        columns.Add(left);
        columns.Add(right);
    }

    private bool IsInvalid(Song song) => NpcWorld.Instance.IsSongInvalid(song, target.role);

    private bool AlreadySung(Song song) => sung.Contains((target.role, song));

    private void Choose(Song song)
    {
        if (target == null || IsInvalid(song) || AlreadySung(song)) return;
        if (Advances(song))
        {
            sung.Add((target.role, song));
            Sang = true;
            Close();
            return;
        }

        coherence--;
        lost = coherence <= 0;
        ShowMessage(lost ? "You got caught." : $"Bad idea. Coherence: {coherence}");
    }

    private bool Advances(Song song)
    {
        if (target.followsRules) return NpcWorld.Instance.PlaySong(song, target.role) > 0;
        if (!target.TryGetEntry(target.GetCurrentHour(), out var entry) || song != entry.advanceSong) return false;
        target.phase = Mathf.Max(target.phase, entry.minPhase + 1);
        return true;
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
