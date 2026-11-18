using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class NpcWorld : MonoBehaviour
{
    private static NpcWorld s_Instance;
    public static NpcWorld Instance => s_Instance != null ? s_Instance : new GameObject(nameof(NpcWorld)).AddComponent<NpcWorld>();

    private readonly Dictionary<Role, InternalState> m_Npcs = new();
    private readonly List<Rule> m_Rules = new();
    private readonly List<SongEffect> m_SongEffects = new();
    private readonly List<InvalidSong> m_InvalidSongs = new();
    private readonly List<Chatter> m_Chatter = new();
    private readonly Dictionary<Role, Rule> m_Followed = new(); // only for Trace

    // Temporary: traces songs, state changes and rule switches. Remove it and every call to it when done.
    internal static void Trace(string message) => Debug.Log($"[Rules] {message}");

    private static string Describe(Rule rule)
    {
        string conditions = string.Join(" & ", rule.conditions.Select(c => (c.who == Role.Default ? "" : $"{c.who} ") + (c.negate ? "not " : "") + c.pattern));
        string firstLine = rule.entry.conversation != null && rule.entry.conversation.lines.Count > 0 ? rule.entry.conversation.lines[0].text : "(no lines)";
        return $"'{rule.id}' [{(conditions.Length > 0 ? conditions : "no conditions")}] \"{firstLine}\"";
    }

    void Awake()
    {
        s_Instance = this;
        foreach (InternalState npc in FindObjectsByType<InternalState>(FindObjectsInactive.Include)) Register(npc);
    }

    // Also re-keys an NPC whose role changed since it was registered.
    public void Register(InternalState npc)
    {
        npc.data.EnsureInitialized();
        foreach (Role old in m_Npcs.Where(pair => pair.Value == npc).Select(pair => pair.Key).ToList()) m_Npcs.Remove(old);
        if (!m_Npcs.TryAdd(npc.data.characterRole, npc))
            Debug.LogWarning($"{npc.name} and {m_Npcs[npc.data.characterRole].name} share the role {npc.data.characterRole}.", npc);
    }

    public bool Has(Role role) => m_Npcs.ContainsKey(role);

    public bool TryGetNpc(Role role, out InternalState npc) => m_Npcs.TryGetValue(role, out npc);

    // NPCs without rules (e.g. old NpcTest graphs) keep using their Inspector schedule.
    public bool HasRules(Role role) => m_Rules.Exists(rule => rule.owner == role);

    public void AddRule(Rule rule)
    {
        if (m_Rules.Exists(r => r.owner == rule.owner && r.id == rule.id)) Debug.LogWarning($"{rule.owner} has two rules called '{rule.id}'.");
        m_Rules.Add(rule);
    }

    public void AddSongEffect(SongEffect effect) => m_SongEffects.Add(effect);

    public void AddInvalidSong(InvalidSong invalid) => m_InvalidSongs.Add(invalid);

    public void AddChatter(Chatter chatter) => m_Chatter.Add(chatter);

    // The best matching Auto Says lines, ranked like schedule entries.
    public bool TryGetChatter(Role role, out AutomaticPhase phase)
    {
        Chatter best = null;
        foreach (Chatter chatter in m_Chatter)
        {
            if (chatter.owner != role || !Holds(role, chatter.conditions)) continue;
            if (best == null || Outranks(chatter.conditions, best.conditions)) best = chatter;
        }
        phase = best != null ? best.phase : default;
        return best != null;
    }

    // The player can sing to an NPC while at least one of its On Song reactions applies.
    public bool CanReactToSongs(Role listener) => m_SongEffects.Exists(e => e.owner == listener && Holds(e.owner, e.conditions));

    public bool IsSongInvalid(Song song, Role listener) =>
        m_InvalidSongs.Exists(i => i.song == song && i.owner == listener && Holds(i.owner, i.conditions));

    public const float MeetingRadius = 4f;

    public bool TrySelect(Role role, int hour, out ScheduleEntry entry)
    {
        entry = default;
        if (!m_Npcs.TryGetValue(role, out InternalState npc)) return false;

        Rule best = Best(role, hour, checkMeetings: true);
        if (!m_Followed.TryGetValue(role, out Rule followed) || followed != best)
        {
            m_Followed[role] = best;
            Trace($"{role} at hour {hour}, storyline {npc.data.storyline}: follows {(best != null ? Describe(best) : "nothing")}");
        }
        if (best == null) return false;

        if (npc.data.routine != best.id)
        {
            npc.data.cameFrom = npc.data.routine;
            npc.data.routine = best.id;
        }
        entry = best.entry;
        return true;
    }

    // Storyline checks rank first, then the number of other values checked; a tie goes to the rule added first.
    private Rule Best(Role role, int hour, bool checkMeetings)
    {
        Rule best = null;
        foreach (Rule rule in m_Rules)
        {
            if (rule.owner != role || !rule.entry.Covers(hour) || !Holds(role, rule.conditions, rule.id)) continue;
            if (checkMeetings && !OthersPlanToBeThere(rule, hour)) continue;
            if (best == null || Outranks(rule.conditions, best.conditions)) best = rule;
        }
        return best;
    }

    // An entry whose conversation has lines for other characters only applies while each of them plans to be nearby.
    // Their plans are checked without their own meetings, so two NPCs waiting on each other can't loop.
    private bool OthersPlanToBeThere(Rule rule, int hour)
    {
        foreach (Role other in OtherSpeakers(rule.entry.conversation, rule.owner))
        {
            if (rule.entry.target == null || !TryPlannedTarget(other, hour, out GameObject theirs)) return false;
            if (Vector3.Distance(theirs.transform.position, rule.entry.target.transform.position) > MeetingRadius) return false;
        }
        return true;
    }

    private bool TryPlannedTarget(Role role, int hour, out GameObject target)
    {
        target = null;
        if (HasRules(role))
            target = Best(role, hour, checkMeetings: false)?.entry.target;
        else if (m_Npcs.TryGetValue(role, out InternalState npc) && npc.TryGetComponent(out NpcSchedule schedule)
                 && schedule.TryGetEntry(hour, out ScheduleEntry entry))
            target = entry.target;
        return target != null;
    }

    public static List<Role> OtherSpeakers(Conversation conversation, Role host)
    {
        var others = new List<Role>();
        if (conversation == null) return others;
        foreach (ConversationLine line in conversation.lines)
        {
            if (line.speaker != host && line.speaker != Role.Default && !others.Contains(line.speaker)) others.Add(line.speaker);
        }
        return others;
    }

    // Checks every effect before applying any, so one effect can't decide whether another applies.
    public int PlaySong(Song song, Role listener)
    {
        List<SongEffect> matching = m_SongEffects.FindAll(e => e.song == song && e.owner == listener && Holds(e.owner, e.conditions));
        int hour = AdvancingClock.Instance != null ? AdvancingClock.Instance.Hour : -1;
        string routine = m_Npcs.TryGetValue(listener, out InternalState heard) ? heard.data.routine : "?";
        Trace($"{song.name} sung to {listener} at hour {hour}, routine '{routine}': {matching.Count} reaction(s)");
        foreach (SongEffect e in matching) Apply(e.owner, e.effect);
        return matching.Count;
    }

    public void Apply(Role owner, StateEffect effect)
    {
        Role who = effect.who == Role.Default ? owner : effect.who;
        if (m_Npcs.TryGetValue(who, out InternalState npc))
        {
            string before = npc.data.storyline;
            npc.data = effect.pattern.ApplyTo(npc.data);
            Trace($"{who} set {effect.pattern} (storyline {before} -> {npc.data.storyline})");
        }
        else Debug.LogWarning($"No NPC with role {who}, so '{effect.pattern}' was skipped.");
    }

    public bool Holds(Role owner, List<StateCondition> conditions, string candidate = null) =>
        conditions.TrueForAll(c => Holds(owner, c, candidate));

    public bool Holds(Role owner, StateCondition c, string candidate = null)
    {
        Role who = c.who == Role.Default ? owner : c.who;
        if (!m_Npcs.TryGetValue(who, out InternalState npc)) return false;

        InternalStateData view = npc.data;
        // Switching to another rule means coming from the current one.
        if (who == owner && candidate != null && candidate != view.routine) view.cameFrom = view.routine;
        return c.pattern.Matches(view) != c.negate;
    }

    private static bool Outranks(List<StateCondition> a, List<StateCondition> b) =>
        StoryWeight(a) != StoryWeight(b) ? StoryWeight(a) > StoryWeight(b) : Specificity(a) > Specificity(b);

    private static int StoryWeight(List<StateCondition> conditions) =>
        conditions.Sum(c => (c.pattern.HasStoryline ? 1 : 0) + (c.pattern.HasPreviousStoryline ? 1 : 0));

    private static int Specificity(List<StateCondition> conditions) => conditions.Sum(c => c.pattern.Count);
}
