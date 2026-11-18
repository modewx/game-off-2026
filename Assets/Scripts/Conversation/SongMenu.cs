using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class SongMenu : MonoBehaviour
{
    [SerializeField] UIDocument document;
    [SerializeField] float talkRadius = 3f;
    [SerializeField] int coherence = 3;

    private ConversationRunner runner;
    private NpcSchedule target;
    private ScheduleEntry targetEntry;
    private bool open;
    private bool lost;

    void Start()
    {
        runner = GetComponent<ConversationRunner>();
        document.rootVisualElement.style.display = DisplayStyle.None;
    }

    public void OnInteract(InputValue value)
    {
        if (!value.isPressed || lost || runner.Listening) return;
        if (open) Close();
        else if (CharacterTime.World == TimeState.Running) Open();
    }

    private void Open()
    {
        if (!TryFindTarget()) return;

        open = true;
        if (target.TryGetComponent(out InternalState state)) state.BeginInteraction();
        CharacterTime.SetState(TimeState.Paused);

        var root = ResetRoot();
        root.style.flexDirection = FlexDirection.Row;

        var left = Column($"Journal (Coherence: {coherence})");
        foreach (var note in runner.journal) left.Add(Text(note, 18));

        var right = Column("Songs");
        foreach (var song in runner.songs)
        {
            bool invalid = IsInvalid(song);
            var button = new Button(() => Choose(song)) { text = invalid ? $"{song.name} (invalidated)" : song.name };
            button.SetEnabled(!invalid);
            button.style.fontSize = 18;
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.marginBottom = 8;
            right.Add(button);
        }

        root.Add(left);
        root.Add(right);
    }

    private bool TryFindTarget()
    {
        target = null;
        float best = talkRadius;
        foreach (var npc in FindObjectsByType<NpcSchedule>(FindObjectsSortMode.None))
        {
            float distance = Vector3.Distance(npc.transform.position, transform.position);
            if (distance > best) continue;
            if (!npc.TryGetEntry(npc.GetCurrentHour(), out var entry) || !CanSingTo(npc, entry)) continue;
            best = distance;
            target = npc;
            targetEntry = entry;
        }
        return target != null;
    }

    // Rule-driven NPCs: an On Song reaction applies and they're ready (arrived, arrival lines done).
    // Old schedule NPCs still use advanceSong.
    private static bool CanSingTo(NpcSchedule npc, ScheduleEntry entry)
    {
        if (!NpcWorld.Instance.HasRules(npc.role)) return entry.advanceSong != null;
        return npc.TryGetComponent(out InternalState state) && state.data.interactState == InteractState.ReadyToInteract
            && NpcWorld.Instance.CanReactToSongs(npc.role);
    }

    private bool IsInvalid(Song song) => NpcWorld.Instance.IsSongInvalid(song, target.role);

    private void Choose(Song song)
    {
        if (IsInvalid(song)) return;
        if (NpcWorld.Instance.HasRules(target.role))
        {
            if (NpcWorld.Instance.PlaySong(song, target.role) > 0)
            {
                Close();
                return;
            }
        }
        else if (song == targetEntry.advanceSong)
        {
            target.phase = Mathf.Max(target.phase, targetEntry.minPhase + 1);
            Close();
            return;
        }

        coherence--;
        lost = coherence <= 0;
        ShowMessage(lost ? "You got caught." : $"Bad idea. Coherence: {coherence}");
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
        if (target != null && target.TryGetComponent(out InternalState state)) state.EndInteraction();
        CharacterTime.SetState(TimeState.Running);
        open = false;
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
