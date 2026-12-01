using System.Collections.Generic;
using FMODUnity;
using UnityEngine;
using UnityEngine.Rendering;

public class CharacterEffects : MonoBehaviour
{
    [Header("Squash")]
    [SerializeField, Range(0.3f, 1f)] float flatHeight = 0.7f;
    [SerializeField] float impactSeconds = 0.12f;
    [SerializeField] float releaseBounce = 9f;
    [SerializeField] float releaseDamping = 6f;
    [Header("Dizzy")]
    [SerializeField] int starCount = 5;
    [SerializeField] int dotsPerStar = 1;
    [SerializeField] float starSize = 0.13f;
    [SerializeField] float starThinness = 0.3f;
    [SerializeField] float coreSize = 0.03f;
    [SerializeField] int glintsPerStar = 4;
    [SerializeField] float glintSize = 0.022f;
    [SerializeField] float glintDistance = 0.075f;
    [SerializeField] float dotSize = 0.035f;
    [SerializeField] float orbitRadius = 0.3f;
    [SerializeField] float orbitSpeed = 1.2f;
    [SerializeField] float twinkleSpeed = 0.5f;
    [SerializeField] float headGap = 0.1f;
    [SerializeField] Color starColor = new(1f, 0.85f, 0.2f);
    [SerializeField] Color glintColor = Color.white;
    [SerializeField] Color dotColor = Color.white;
    [Header("Reaction")]
    [SerializeField] float iconSize = 0.22f;
    [SerializeField] float iconRise = 0.15f;
    [SerializeField] float hopHeight = 0.12f;
    [SerializeField] float droopDepth = 0.15f;
    [SerializeField] float shakeAmount = 0.04f;
    [Header("Drunk")]
    [SerializeField] float swayAngle = 5f;
    [SerializeField] float swaySpeed = 1.6f;
    [SerializeField] int bubblesPerLevel = 3;
    [SerializeField] float bubbleSize = 0.06f;
    [SerializeField] float bubbleRise = 0.45f;
    [SerializeField] float bubbleSpeed = 0.35f;
    [SerializeField] Color bubbleColor = new(0.8f, 0.95f, 1f, 0.9f);
    [Header("Song Worked")]
    [SerializeField] float growAmount = 0.25f;
    [SerializeField] float growSeconds = 0.35f;
    [SerializeField] float shrinkSeconds = 0.6f;
    [SerializeField] float shineSeconds = 3f;
    [SerializeField] int shineSparkles = 8;
    [SerializeField] float shineSparkleSize = 0.07f;
    [SerializeField] float shineRadius = 0.35f;
    [SerializeField] Color shineColor = new(1f, 0.85f, 0.3f);
    [SerializeField] Color flashColor = new(1f, 0.95f, 0.7f);
    [SerializeField] EventReference[] songSounds;
    [Header("Song Failed")]
    [SerializeField] float shrinkAmount = 0.15f;
    [SerializeField] float failShake = 0.05f;
    [SerializeField] float crossSize = 0.24f;
    [SerializeField] Color crossColor = new(0.95f, 0.15f, 0.15f);
    [SerializeField] Color failColor = new(0.6f, 0.5f, 0.75f);
    [Header("Coherence Lost")]
    [SerializeField] float heartSize = 0.12f;
    [SerializeField] float heartGap = 0.05f;
    [SerializeField] float emptyHeartScale = 1.3f;
    [SerializeField] float heartBeatSeconds = 0.3f;
    [SerializeField] Color heartColor = new(0.85f, 0.05f, 0.12f);
    [SerializeField] Color emptyHeartColor = new(0.12f, 0.03f, 0.05f, 0.85f);
    [SerializeField] float coherenceSeconds = 1.6f;
    [SerializeField] float coherenceShake = 0.06f;
    [SerializeField] Color hurtColor = new(1f, 0.35f, 0.35f);
    [Header("Dancing")]
    [SerializeField] float danceBeatsPerMinute = 120f;
    [SerializeField] float danceHop = 0.08f;
    [SerializeField] float danceSway = 0.05f;
    [SerializeField] float danceLeanAngle = 8f;
    [SerializeField] int noteCount = 3;
    [SerializeField] float noteSize = 0.16f;
    [SerializeField] float noteRise = 0.4f;
    [SerializeField] Color[] noteColors = { new(1f, 0.45f, 0.7f), new(1f, 0.85f, 0.25f), new(0.4f, 0.85f, 1f) };
    [Header("Performing")]
    [SerializeField] float performBeatsPerMinute = 80f;
    [SerializeField] float performLeanAngle = 6f;
    [SerializeField] float performBreath = 0.05f;
    [SerializeField] int performNoteCount = 4;
    [SerializeField] float performNoteSpread = 0.45f;
    [SerializeField] float bowSeconds = 0.6f;
    [SerializeField] float bowDepth = 0.18f;
    [Header("Smoke")]
    [SerializeField] Color smokeColor = new(0.5f, 0.25f, 0.7f);
    [SerializeField] int smokePuffs = 12;
    [SerializeField] float smokePuffSize = 0.32f;
    [SerializeField] float smokeSpread = 0.35f;
    [SerializeField] float smokeRise = 0.7f;
    [SerializeField] float revealDelay = 0.15f;
    [SerializeField] float smokeLingerSeconds = 0.5f;
    [SerializeField] float smokeSinkSeconds = 0.8f;
    [SerializeField] int feetPuffs = 16;
    [SerializeField] int risingPuffs = 12;
    [SerializeField] float feetPuffSize = 0.22f;
    [SerializeField] float feetSmokeRadius = 0.3f;
    [SerializeField] float feetSwirlSpeed = 0.6f;
    [SerializeField] float feetFlowSpeed = 0.35f;
    [SerializeField, Range(0f, 1.5f)] float feetRise = 1.1f;
    [SerializeField] float vanishSmokeSeconds = 0.9f;

    private CharacterTime time;
    private InternalState state;
    private Transform body;
    private Quaternion bodyRotation;
    private float drunkPhase;
    private Transform bubbleGroup;
    private readonly List<Transform> bubbles = new();
    private Transform noteGroup;
    private readonly List<Transform> notes = new();
    private bool performing;
    private float performTime;
    private float bowTime = -1f;
    private float performLean;
    private Vector3 performStretch = Vector3.one;
    private Transform performNoteGroup;
    private readonly List<Transform> performNotes = new();
    private Vector3 reactionOffset;
    private Vector3 squashStretch = Vector3.one;
    private Vector3 reactionStretch = Vector3.one;
    private float noticedReactionAt;
    private float shineTime = float.PositiveInfinity;
    private bool shining;
    private Vector3 songOffset;
    private Transform cross;
    private float coherenceTime = -1f;
    private float hitStrength;
    private int keptHearts;
    private Vector3 coherenceOffset;
    private Transform heartRow;
    private readonly List<HeartSlot> hearts = new();
    private Transform shine;
    private readonly List<Transform> shineItems = new();
    private SpriteRenderer[] sprites;
    private Color[] spriteColors;
    private Vector3 danceOffset;
    private float drunkLean;
    private float danceLean;
    private Vector3 baseScale;
    private Vector3 basePosition;
    private float squashTime = -1f;
    private float flatSeconds;
    private float dizzyLeft;
    private float headHeight;
    private Transform dizzy;
    private readonly List<Transform> orbit = new();
    private readonly List<Transform> glints = new();
    private readonly Dictionary<ReactionIcon, Transform> icons = new();
    private StateReaction reaction;
    private float reactionTime = -1f;
    private Transform shownIcon;
    private bool wasVisible;
    private bool vanishing;
    private float smokeTime = -1f;
    private float smokeSeed;
    private Vector3 smokeAnchor;
    private Transform smokeGroup;
    private readonly List<SpriteRenderer> smokeCloud = new();
    private readonly List<SpriteRenderer> smokeFeet = new();
    private readonly List<SpriteRenderer> smokeRising = new();

    public Color HeartColor => heartColor;
    public Color EmptyHeartColor => emptyHeartColor;
    public float EmptyHeartScale => emptyHeartScale;
    public float HeartBeatSeconds => heartBeatSeconds;

    private bool spriteVisible;

    private GameObject spritesParent;

    private void Awake()
    {
        spritesParent = this.transform.Find("Main").gameObject;
    }

    void Start()
    {
        time = System.Array.Find(GetComponentsInParent<CharacterTime>(), candidate => candidate.enabled);
        state = GetComponentInParent<InternalState>();
        body = transform.Find("Main");
        if (body != null) bodyRotation = body.localRotation;
        drunkPhase = Random.value * 10f;
        baseScale = transform.localScale;
        basePosition = transform.localPosition;
        headHeight = HeadHeight();
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        spriteColors = System.Array.ConvertAll(sprites, part => part.color);
        if (state == null) return;
        noticedReactionAt = state.data.songReactionAt;
        wasVisible = state.data.physicalAppearance != PhysicalAppearance.Invisible;
        if (wasVisible && state.data.characterRole == Role.Devil) smokeTime = 0f;
    }

    private void NoticeSong()
    {
        if (state == null || state.data.songReaction == SongReaction.None || state.data.songReactionAt == noticedReactionAt) return;
        noticedReactionAt = state.data.songReactionAt;
        shineTime = 0f;
        headHeight = HeadHeight();
        if (state.data.songReaction == SongReaction.Worked) Sfx.PlayAny(songSounds, transform.position);
    }

    public void LoseCoherence(int left, int max)
    {
        if (max <= 0) return;
        if (heartRow == null) heartRow = CreateHearts(max);
        keptHearts = left;
        hitStrength = 1f - Mathf.Clamp01(left / (float)max);
        headHeight = HeadHeight();
        coherenceTime = 0f;
    }

    public void Fall(float stunSeconds)
    {
        headHeight = HeadHeight();
        squashTime = 0f;
        flatSeconds = stunSeconds;
        dizzyLeft = stunSeconds;
    }

    public void React(StateReaction next)
    {
        if (shownIcon != null) shownIcon.gameObject.SetActive(false);
        reaction = next;
        reactionTime = 0f;
        headHeight = HeadHeight();
        shownIcon = Icon(next.icon);
        if (shownIcon == null) return;
        foreach (var part in shownIcon.GetComponentsInChildren<SpriteRenderer>(true)) part.color = next.color;
        shownIcon.gameObject.SetActive(true);
    }

    void Update()
    {
        NoticeSong();
        // a Devil line freezes everyone else, but the jester still sings and its listeners still react to the song
        if (time != null && time.state == TimeState.Frozen && !OnStage && !Reacting) return;

        MakeVisible();
        Smoke();
        Squash();
        Reaction();
        Dizzy();
        Drunk();
        Dance();
        Perform();
        float grow = Shine();
        CoherenceLost();
        Vector3 stretch = Vector3.Scale(squashStretch, Vector3.Scale(reactionStretch, performStretch));
        transform.localPosition = basePosition + reactionOffset + danceOffset + songOffset + coherenceOffset;
        transform.localScale = Vector3.Scale(baseScale, stretch) * grow;
        if (body != null) body.localRotation = bodyRotation * Quaternion.Euler(0f, 0f, drunkLean + danceLean + performLean);
    }

    public void StartPerforming()
    {
        performing = true;
        performTime = 0f;
        bowTime = -1f;
        headHeight = HeadHeight();
    }

    public void StopPerforming()
    {
        performing = false;
        bowTime = 0f;
    }

    private bool OnStage => performing || bowTime >= 0f;

    private void Perform()
    {
        float beat = performTime * performBeatsPerMinute / 60f;
        float wave = Mathf.Sin(beat * Mathf.PI);
        if (performing)
        {
            performTime += Time.deltaTime;
            float breath = performBreath * Mathf.Abs(wave);
            performLean = performLeanAngle * wave;
            performStretch = new Vector3(1f - breath * 0.5f, 1f + breath, 1f);
        }
        else if (bowTime >= 0f)
        {
            bowTime += Time.deltaTime;
            float bow = bowDepth * Mathf.Sin(Mathf.Clamp01(bowTime / bowSeconds) * Mathf.PI);
            performLean = 0f;
            performStretch = new Vector3(1f + bow * 0.5f, 1f - bow, 1f);
            if (bowTime >= bowSeconds) bowTime = -1f;
        }

        if (performing && performNoteGroup == null) performNoteGroup = CreateNotes("Song Notes", performNoteCount, performNotes);
        if (performNoteGroup == null) return;
        performNoteGroup.gameObject.SetActive(performing);
        if (!performing) return;

        Camera camera = Camera.main;
        Quaternion facing = camera != null ? camera.transform.rotation : Quaternion.identity;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        for (int i = 0; i < performNotes.Count; i++)
        {
            float life = Mathf.Repeat(beat * 0.5f + i / (float)performNotes.Count, 1f);
            float side = i % 2 == 0 ? 1f : -1f;
            Transform note = performNotes[i];
            note.position = Root.position + Vector3.up * (headHeight * 0.8f + noteRise * 0.5f * life) + right * side * performNoteSpread * life;
            note.rotation = facing * Quaternion.Euler(0f, 0f, -side * 25f * life);
            note.localScale = Vector3.one * noteSize * (life < 0.15f ? EaseOutBack(life / 0.15f) : 1f);
            SetAlpha(note, life > 0.6f ? (1f - life) / 0.4f : 1f);
        }
    }

    //private void MakeVisible()
    //{

    //    //Debug.Log($"--------- MakeVisible {state.data.physicalAppearance}");
    //    if (state.data.physicalAppearance == (spriteVisible? PhysicalAppearance.Visible: PhysicalAppearance.Invisible) )
    //    {
    //        return;
    //    }
    //    spriteVisible = state.data.physicalAppearance == PhysicalAppearance.Visible;
    //    if (spriteVisible)
    //    {
    //        spritesParent.SetActive(spriteVisible);
    //    }

    //}
    private void MakeVisible()
    {
        if (state == null || body == null) return;
        bool visible = state.data.physicalAppearance != PhysicalAppearance.Invisible;
        if (visible != wasVisible)
        {
            wasVisible = visible;
            vanishing = !visible;
            smokeTime = 0f;
            smokeSeed = Random.value * Mathf.PI * 2f;
        }
        if (visible) smokeAnchor = Root.position;
        // Only the Devil comes out of smoke. Smoke doesn't run anyone else's smoke time, so waiting for it would keep a
        // character hidden once for good.
        bool smoking = state.data.characterRole == Role.Devil && smokeTime >= 0f && smokeTime < revealDelay;
        bool shown = visible && !smoking;
        if (body.gameObject.activeSelf != shown) body.gameObject.SetActive(shown);
    }

    private void Smoke()
    {
        if (state.data.characterRole != Role.Devil) return;
        if (smokeTime < 0f) return;
        smokeTime += Time.deltaTime;
        if (smokeGroup == null) smokeGroup = CreateSmoke();
        bool gone = vanishing && smokeTime >= vanishSmokeSeconds;
        smokeGroup.gameObject.SetActive(!gone);
        if (gone)
        {
            smokeTime = -1f;
            return;
        }

        float progress = vanishing ? smokeTime / vanishSmokeSeconds : 0f;
        float popSeconds = vanishing ? 0.12f : 0.25f;
        float shrink = 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.2f) / 0.8f);
        float expand = vanishing ? 0.8f * progress : 0.2f * Mathf.Clamp01(smokeTime / smokeLingerSeconds);
        float rise = smokeRise * progress;
        float fade = progress > 0.7f ? (1f - progress) / 0.3f : 1f;
        float sink = vanishing ? 0f : Mathf.SmoothStep(0f, 1f, (smokeTime - smokeLingerSeconds) / smokeSinkSeconds);

        Camera camera = Camera.main;
        Quaternion facing = camera != null ? camera.transform.rotation : Quaternion.identity;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        Vector3 up = camera != null ? camera.transform.up : Vector3.up;
        Vector3 forward = camera != null ? camera.transform.forward : Vector3.forward;
        Vector3 sprite = body != null ? body.position : transform.position;
        float depth = Vector3.Dot(smokeAnchor + sprite - Root.position, forward);

        (Vector3 offset, float size, float alpha, float spin, bool behind) Feet(int k, bool rising)
        {
            float flow = smokeTime * feetFlowSpeed * (rising ? 0.75f : 1f) * (0.7f + 0.6f * Hash(k, -1)) + Hash(k, -2) + smokeSeed;
            int cycle = Mathf.FloorToInt(flow);
            float life = flow - cycle;
            float Roll(int n) => Hash(k, cycle * 8 + n);

            float lift = rising ? 0.6f + 0.4f * Roll(0) : Roll(0) * Roll(0);
            float height = feetPuffSize * 0.3f + lift * feetRise * headHeight * (rising ? life : life * (2f - life));
            float angle = Roll(1) * Mathf.PI * 2f + (Roll(2) * 2f - 1f) * feetSwirlSpeed * 2f * life;
            float drift = (0.3f + 0.9f * Roll(4)) * life * (rising ? 0.4f : 1f);
            float radius = feetSmokeRadius * (0.3f + 0.5f * Roll(3) + drift) * (1f - 0.5f * lift);
            Vector3 wander = new Vector3(Mathf.PerlinNoise(k * 3.7f, smokeTime * 0.6f) - 0.5f, 0f, Mathf.PerlinNoise(smokeTime * 0.6f, k * 5.3f) - 0.5f);
            Vector3 around = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius + wander * feetSmokeRadius * 0.8f;

            float growth = rising ? 1.6f * (0.8f + 0.6f * life) : (0.7f + 0.6f * life) * (1f - 0.4f * lift * life);
            float size = feetPuffSize * (0.6f + 0.6f * Roll(5)) * growth;
            float fadeOut = Mathf.Clamp01((1f - life) / (rising ? 0.6f : 0.45f));
            float alpha = Mathf.Clamp01(life / 0.15f) * fadeOut * (rising ? 1f : 1f - 0.3f * lift);
            float spin = Roll(6) * 360f + (Roll(7) * 2f - 1f) * 120f * life;
            return (around + Vector3.up * height, size, alpha, spin, Vector3.Dot(around, forward) > 0f);
        }

        void Place(SpriteRenderer puff, int k, Vector3 offset, float size, float alpha, float spin, bool behind)
        {
            Vector3 position = smokeAnchor + offset;
            float gap = (behind ? 0.03f : -0.03f) - k * 0.0005f;
            position += forward * (depth + gap - Vector3.Dot(position, forward));
            puff.transform.SetPositionAndRotation(position, facing * Quaternion.Euler(0f, 0f, spin));
            puff.transform.localScale = Vector3.one * size;
            Color color = Color.Lerp(smokeColor, Color.black, 0.3f * Mathf.Repeat(k * 0.618f, 1f));
            color.a *= alpha;
            puff.color = color;
        }

        for (int i = 0; i < smokeCloud.Count; i++)
        {
            float distance = Mathf.Sqrt((i + 0.5f) / smokeCloud.Count);
            float angle = smokeSeed + i * 2.39996f;
            float pop = EaseOutBack(Mathf.Clamp01((smokeTime - distance * 0.08f) / popSeconds));
            float spread = smokeSpread * distance * (0.4f + 0.6f * pop + expand);
            Vector3 cloud = Vector3.up * (headHeight * 0.5f + rise * (0.5f + distance))
                          + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle) * 1.3f) * spread;
            float cloudSize = smokePuffSize * (1.2f - 0.5f * distance) * pop * shrink;
            float cloudSpin = Hash(i, -3) * 360f + smokeTime * (Hash(i, -4) * 2f - 1f) * 40f;
            var feet = Feet(i, false);
            Place(smokeCloud[i], i, Vector3.Lerp(cloud, feet.offset, sink), Mathf.Lerp(cloudSize, feet.size, sink),
                  vanishing ? fade : Mathf.Lerp(1f, feet.alpha, sink), Mathf.Lerp(cloudSpin, feet.spin, sink), sink > 0.5f && feet.behind);
        }
        for (int j = 0; j < smokeFeet.Count + smokeRising.Count; j++)
        {
            bool rising = j >= smokeFeet.Count;
            int k = smokeCloud.Count + j;
            var feet = Feet(k, rising);
            Place(rising ? smokeRising[j - smokeFeet.Count] : smokeFeet[j], k, feet.offset + Vector3.up * rise, feet.size * (1f + progress),
                  feet.alpha * (vanishing ? fade : sink), feet.spin, feet.behind);
        }
    }

    private static float Hash(int a, int b)
    {
        uint h = (uint)a * 374761393u + (uint)b * 668265263u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return (h ^ (h >> 16)) / 4294967296f;
    }

    private Transform CreateSmoke()
    {
        Transform group = NewChild("Smoke", Root);
        for (int i = 0; i < smokePuffs + feetPuffs + risingPuffs; i++)
            (i < smokePuffs ? smokeCloud : i < smokePuffs + feetPuffs ? smokeFeet : smokeRising).Add(ProceduralSprites.Shape(group, ProceduralSprites.Smoke, smokeColor, Vector2.one, Vector2.zero, 0f, 0).GetComponent<SpriteRenderer>());
        return group;
    }

    private void Squash()
    {
        if (squashTime < 0f) return;
        squashTime += Time.deltaTime;
        float height;
        if (squashTime < flatSeconds)
        {
            float impact = 1f - Mathf.Pow(1f - Mathf.Clamp01(squashTime / impactSeconds), 3f);
            height = Mathf.Lerp(1f, flatHeight, impact);
        }
        else
        {
            float release = squashTime - flatSeconds;
            float envelope = (1f - flatHeight) * Mathf.Exp(-releaseDamping * release);
            if (envelope < 0.005f)
            {
                squashStretch = Vector3.one;
                squashTime = -1f;
                return;
            }
            height = 1f - envelope * Mathf.Cos(releaseBounce * release);
        }
        squashStretch = new Vector3(1f / Mathf.Sqrt(height), height, 1f);
    }

    private void Reaction()
    {
        if (reactionTime < 0f) return;
        reactionTime += Time.deltaTime;
        float progress = Mathf.Clamp01(reactionTime / Mathf.Max(0.01f, reaction.seconds));
        float fade = 1f - progress;

        Vector3 offset = Vector3.zero;
        Vector3 stretch = Vector3.one;
        switch (reaction.motion)
        {
            case ReactionMotion.Hop:
                offset.y = hopHeight * Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 2f)) * fade;
                break;
            case ReactionMotion.Droop:
                float droop = droopDepth * Mathf.Sin(progress * Mathf.PI);
                stretch = new Vector3(1f + droop * 0.5f, 1f - droop, 1f);
                break;
            case ReactionMotion.Shake:
                offset.x = shakeAmount * Mathf.Sin(reactionTime * 60f) * fade;
                break;
        }
        reactionOffset = offset;
        reactionStretch = squashTime < 0f ? stretch : Vector3.one;

        if (shownIcon != null)
        {
            float pop = progress < 0.15f ? EaseOutBack(progress / 0.15f) : 1f;
            if (reaction.icon == ReactionIcon.Anger) pop *= 1f + 0.12f * Mathf.Sin(reactionTime * 18f);
            float alpha = progress > 0.7f ? (1f - progress) / 0.3f : 1f;
            shownIcon.position = AboveHead(headHeight, headGap + iconSize * 0.5f + iconRise * progress);
            shownIcon.rotation = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;
            shownIcon.localScale = Vector3.one * iconSize * pop;
            foreach (var part in shownIcon.GetComponentsInChildren<SpriteRenderer>())
            {
                Color color = part.color;
                color.a = reaction.color.a * alpha;
                part.color = color;
            }
        }

        if (progress < 1f) return;
        reactionTime = -1f;
        reactionOffset = Vector3.zero;
        reactionStretch = Vector3.one;
        if (shownIcon != null) shownIcon.gameObject.SetActive(false);
        shownIcon = null;
    }

    private static float EaseOutBack(float x)
    {
        const float overshoot = 1.70158f;
        float t = x - 1f;
        return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
    }

    private Transform Icon(ReactionIcon kind)
    {
        if (kind == ReactionIcon.None) return null;
        if (icons.TryGetValue(kind, out Transform icon)) return icon;

        icon = new GameObject(kind.ToString()).transform;
        icon.SetParent(Root, false);
        switch (kind)
        {
            case ReactionIcon.Heart:
                NewHeart(icon);
                break;
            case ReactionIcon.Tear:
                NewDiamond(icon, Color.white, 0.5f, 1f, 11);
                NewRect(icon, new Vector2(0.42f, 0.42f), new Vector2(0f, -0.16f), 45f);
                break;
            case ReactionIcon.Anger:
                const float gap = 0.09f, arm = 0.38f, thick = 0.14f;
                for (int corner = 0; corner < 4; corner++)
                {
                    float x = corner % 2 == 0 ? 1f : -1f;
                    float y = corner < 2 ? 1f : -1f;
                    NewRect(icon, new Vector2(arm, thick), new Vector2(x * (gap + arm * 0.5f), y * gap), 0f);
                    NewRect(icon, new Vector2(thick, arm), new Vector2(x * gap, y * (gap + arm * 0.5f)), 0f);
                }
                break;
        }
        icon.gameObject.SetActive(false);
        icons[kind] = icon;
        return icon;
    }

    private static SpriteRenderer[] NewHeart(Transform parent, int order = 11)
    {
        var parts = new SpriteRenderer[HeartShape.Parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var (size, position) = HeartShape.Parts[i];
            parts[i] = NewRect(parent, size, position, HeartShape.Angle, order).GetComponent<SpriteRenderer>();
        }
        return parts;
    }

    private static Transform NewRect(Transform parent, Vector2 size, Vector2 position, float angle, int order = 11)
    {
        Transform part = NewSquare(parent, Color.white, 1f, angle, order);
        part.localScale = new Vector3(size.x, size.y, 1f);
        part.localPosition = position;
        return part;
    }

    private void Drunk()
    {
        int level = state != null ? Mathf.Max(0, (int)state.data.drunk - (int)DrunkLevel.Sober) : 0;
        float t = Time.time + drunkPhase;
        drunkLean = swayAngle * level * Mathf.Sin(t * swaySpeed * (0.8f + 0.2f * level));

        int count = level * bubblesPerLevel;
        if (count > 0 && bubbleGroup == null)
        {
            bubbleGroup = new GameObject("Bubbles").transform;
            bubbleGroup.SetParent(Root, false);
        }
        if (bubbleGroup == null) return;
        bubbleGroup.gameObject.SetActive(count > 0);
        if (count == 0) return;
        while (bubbles.Count < count) bubbles.Add(NewBubble());

        Camera camera = Camera.main;
        Quaternion facing = camera != null ? camera.transform.rotation : Quaternion.identity;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        for (int i = 0; i < bubbles.Count; i++)
        {
            Transform item = bubbles[i];
            item.gameObject.SetActive(i < count);
            if (i >= count) continue;
            float rise = Mathf.Repeat(t * bubbleSpeed * (0.7f + 0.3f * level) + i / (float)count, 1f);
            float side = (i % 2 == 0 ? 1f : -1f) * 0.08f + Mathf.Sin(rise * 7f + i) * 0.06f;
            item.position = Root.position + Vector3.up * (headHeight * 0.85f + rise * bubbleRise) + right * side;
            item.rotation = facing;
            float grow = 0.4f + 0.6f * rise;
            float pop = rise > 0.88f ? 1f + (rise - 0.88f) * 4f : 1f;
            item.localScale = Vector3.one * bubbleSize * grow * pop;
            item.GetComponent<SpriteRenderer>().color = new Color(bubbleColor.r, bubbleColor.g, bubbleColor.b, bubbleColor.a * (rise > 0.88f ? (1f - rise) / 0.12f : 1f));
        }
    }

    private bool Reacting => state != null && state.data.songReaction != SongReaction.None && shineTime < shineSeconds;

    private float Shine()
    {
        if (!Reacting)
        {
            if (shining) StopShining();
            return 1f;
        }
        shining = true;
        shineTime += Time.deltaTime;
        bool songWorked = state.data.songReaction == SongReaction.Worked;
        float progress = Mathf.Clamp01(shineTime / shineSeconds);
        float fade = progress > 0.7f ? (1f - progress) / 0.3f : 1f;

        float grow = EaseOutBack(Mathf.Clamp01(shineTime / growSeconds));
        grow *= 1f - Mathf.SmoothStep(0f, 1f, (shineTime - (shineSeconds - shrinkSeconds)) / shrinkSeconds);
        if (songWorked) grow *= 1f + 0.08f * Mathf.Sin(shineTime * 6f);

        float flash = Mathf.Sin(progress * Mathf.PI);
        Color tint = songWorked ? flashColor : failColor;
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i] != null) sprites[i].color = Color.Lerp(spriteColors[i], tint * spriteColors[i].a, flash * 0.6f);

        songOffset = songWorked ? Vector3.zero : Vector3.right * failShake * Mathf.Sin(shineTime * 14f) * fade;

        float t = Time.time;
        Quaternion facing = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;
        if (shine == null) shine = CreateShine();
        shine.gameObject.SetActive(songWorked);
        if (songWorked)
        {
            Vector3 center = Root.position + Vector3.up * headHeight * 0.5f;
            Vector3 right = Camera.main != null ? Camera.main.transform.right : Vector3.right;
            Vector3 up = Camera.main != null ? Camera.main.transform.up : Vector3.up;
            for (int i = 0; i < shineItems.Count; i++)
            {
                float angle = t * 1.5f + i * Mathf.PI * 2f / shineItems.Count;
                Transform item = shineItems[i];
                item.position = center + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle) * 1.4f) * shineRadius;
                item.rotation = facing * Quaternion.Euler(0f, 0f, 45f + t * 90f);
                item.localScale = Vector3.one * shineSparkleSize * Mathf.Abs(Mathf.Sin(t * 3f + i * 1.7f)) * fade;
            }
        }

        if (cross == null) cross = CreateCross();
        cross.gameObject.SetActive(!songWorked);
        if (!songWorked)
        {
            float pop = progress < 0.1f ? EaseOutBack(progress / 0.1f) : 1f;
            cross.position = AboveHead(headHeight, headGap + crossSize * 0.5f);
            cross.rotation = facing;
            cross.localScale = Vector3.one * crossSize * pop * fade;
        }

        return 1f + (songWorked ? growAmount : -shrinkAmount) * grow;
    }

    private void StopShining()
    {
        shining = false;
        songOffset = Vector3.zero;
        shine.gameObject.SetActive(false);
        cross.gameObject.SetActive(false);
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i] != null) sprites[i].color = spriteColors[i];
    }

    private void CoherenceLost()
    {
        if (coherenceTime < 0f) return;
        coherenceTime += Time.deltaTime;
        float duration = coherenceSeconds * (0.8f + 0.4f * hitStrength);
        float progress = Mathf.Clamp01(coherenceTime / duration);
        float fade = progress > 0.7f ? (1f - progress) / 0.3f : 1f;
        float pop = EaseOutBack(Mathf.Clamp01(coherenceTime / 0.2f));

        coherenceOffset = Vector3.right * coherenceShake * hitStrength * Mathf.Sin(coherenceTime * 45f) * (1f - progress);
        float hurt = 0.7f * hitStrength * Mathf.Sin(Mathf.Min(1f, progress * 3f) * Mathf.PI * 0.5f) * (1f - progress);
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i] != null) sprites[i].color = Color.Lerp(spriteColors[i], hurtColor * spriteColors[i].a, hurt);

        heartRow.gameObject.SetActive(progress < 1f);
        Camera camera = Camera.main;
        heartRow.position = AboveHead(headHeight, headGap + heartSize);
        heartRow.rotation = camera != null ? camera.transform.rotation : Quaternion.identity;
        heartRow.localScale = Vector3.one * pop;

        float jitter = 0.012f * hitStrength;
        for (int i = 0; i < hearts.Count; i++)
        {
            HeartSlot heart = hearts[i];
            bool kept = i < keptHearts;
            bool breaking = i == keptHearts;

            Vector3 spot = Vector3.right * (i - (hearts.Count - 1) * 0.5f) * (heartSize + heartGap);
            if (kept) spot += new Vector3(Mathf.Sin(coherenceTime * 50f + i), Mathf.Cos(coherenceTime * 43f + i * 2f), 0f) * jitter;
            heart.root.localPosition = spot;
            heart.root.localScale = Vector3.one * heartSize;
            Tint(heart.emptyParts, emptyHeartColor, fade);

            heart.fill.gameObject.SetActive(kept || breaking);
            if (!kept && !breaking) continue;

            var (flash, alpha) = HeartShape.Pose(heart.fill, heart.fillParts, breaking ? coherenceTime : 0f, heartBeatSeconds, duration * 0.5f);
            Tint(heart.fillParts, Color.Lerp(heartColor, Color.white, flash), fade * alpha);
        }

        if (progress < 1f) return;
        coherenceTime = -1f;
        coherenceOffset = Vector3.zero;
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i] != null) sprites[i].color = spriteColors[i];
    }

    private struct HeartSlot
    {
        public Transform root;
        public Transform fill;
        public SpriteRenderer[] fillParts;
        public SpriteRenderer[] emptyParts;
    }

    private Transform CreateHearts(int count)
    {
        Transform row = NewChild("Coherence", Root);
        for (int i = 0; i < count; i++)
        {
            Transform root = NewChild("Heart", row);
            Transform empty = NewChild("Empty", root);
            empty.localScale = Vector3.one * emptyHeartScale;
            Transform fill = NewChild("Fill", root);
            hearts.Add(new HeartSlot { root = root, fill = fill, emptyParts = NewHeart(empty, 14), fillParts = NewHeart(fill, 15) });
        }
        return row;
    }

    private static void Tint(SpriteRenderer[] parts, Color color, float alpha)
    {
        color.a *= alpha;
        foreach (var part in parts) part.color = color;
    }

    private static Transform NewChild(string name, Transform parent)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private Transform CreateCross()
    {
        Transform group = new GameObject("Cross").transform;
        group.SetParent(Root, false);
        NewRect(group, new Vector2(1f, 0.24f), Vector2.zero, 45f);
        NewRect(group, new Vector2(1f, 0.24f), Vector2.zero, -45f);
        foreach (var part in group.GetComponentsInChildren<SpriteRenderer>()) part.color = crossColor;
        return group;
    }

    private Transform CreateShine()
    {
        Transform group = new GameObject("Shine").transform;
        group.SetParent(Root, false);
        for (int i = 0; i < shineSparkles; i++) shineItems.Add(NewSquare(group, shineColor, 1f, 45f, 12));
        return group;
    }

    private void Dance()
    {
        bool dancing = state != null && state.data.activity == Activity.Dancing;
        float beat = (Time.time + drunkPhase) * danceBeatsPerMinute / 60f;
        float wave = Mathf.Sin(beat * Mathf.PI);
        danceOffset = dancing ? new Vector3(danceSway * wave, danceHop * Mathf.Abs(wave), 0f) : Vector3.zero;
        danceLean = dancing ? danceLeanAngle * wave : 0f;

        if (dancing && noteGroup == null) noteGroup = CreateNotes("Notes", noteCount, notes);
        if (noteGroup == null) return;
        noteGroup.gameObject.SetActive(dancing);
        if (!dancing) return;

        Camera camera = Camera.main;
        Quaternion facing = camera != null ? camera.transform.rotation : Quaternion.identity;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        for (int i = 0; i < notes.Count; i++)
        {
            float rise = Mathf.Repeat(beat * 0.25f + i / (float)notes.Count, 1f);
            float side = (i - (notes.Count - 1) * 0.5f) * 0.25f + Mathf.Sin(rise * 6f + i) * 0.05f;
            Transform note = notes[i];
            note.position = Root.position + Vector3.up * (headHeight * 0.7f + rise * noteRise) + right * side;
            note.rotation = facing * Quaternion.Euler(0f, 0f, 15f * Mathf.Sin(beat * Mathf.PI + i));
            note.localScale = Vector3.one * noteSize * (rise < 0.15f ? EaseOutBack(rise / 0.15f) : 1f);
            SetAlpha(note, rise > 0.7f ? (1f - rise) / 0.3f : 1f);
        }
    }

    private Transform CreateNotes(string name, int count, List<Transform> into)
    {
        Transform group = NewChild(name, Root);
        for (int i = 0; i < count; i++)
        {
            Transform note = NewChild("Note", group);
            NewRect(note, new Vector2(0.42f, 0.32f), new Vector2(0f, 0f), 20f);
            NewRect(note, new Vector2(0.08f, 0.75f), new Vector2(0.18f, 0.36f), 0f);
            NewRect(note, new Vector2(0.3f, 0.1f), new Vector2(0.3f, 0.66f), -30f);
            Color color = noteColors.Length > 0 ? noteColors[i % noteColors.Length] : Color.white;
            foreach (var part in note.GetComponentsInChildren<SpriteRenderer>()) part.color = color;
            into.Add(note);
        }
        return group;
    }

    private static void SetAlpha(Transform item, float alpha)
    {
        foreach (var part in item.GetComponentsInChildren<SpriteRenderer>())
        {
            Color color = part.color;
            color.a = alpha;
            part.color = color;
        }
    }

    private Transform NewBubble()
    {
        var part = new GameObject("Bubble", typeof(SpriteRenderer));
        part.transform.SetParent(bubbleGroup, false);
        var sprite = part.GetComponent<SpriteRenderer>();
        sprite.sprite = ProceduralSprites.Bubble;
        sprite.sortingOrder = 10;
        return part.transform;
    }


    private void Dizzy()
    {
        dizzyLeft -= Time.deltaTime;
        bool on = dizzyLeft > 0f;
        if (on && dizzy == null) dizzy = CreateDizzy();
        if (dizzy == null) return;
        dizzy.gameObject.SetActive(on);
        if (!on) return;

        float t = Time.time;
        float twinkle = t * twinkleSpeed;
        float flattened = headHeight * transform.localScale.y / baseScale.y;
        Vector3 center = AboveHead(flattened, headGap);
        Quaternion facing = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;
        for (int i = 0; i < orbit.Count; i++)
        {
            float angle = t * orbitSpeed + i * Mathf.PI * 2f / orbit.Count;
            Transform item = orbit[i];
            item.position = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * orbitRadius;
            item.rotation = facing * Quaternion.Euler(0f, 0f, 20f * Mathf.Sin(twinkle * 2f + i));
            item.localScale = Vector3.one * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(twinkle * 3f + i * 1.7f)));
        }
        for (int i = 0; i < glints.Count; i++)
            glints[i].localScale = Vector3.one * glintSize * Mathf.Abs(Mathf.Sin(twinkle * 6f + i * 2.3f));
    }

    private Transform CreateDizzy()
    {
        Transform group = new GameObject("Dizzy").transform;
        group.SetParent(Root, false);
        for (int i = 0; i < starCount; i++)
        {
            Transform star = NewItem("Star", group);
            NewDiamond(star, starColor, starSize * starThinness, starSize, 11);
            NewDiamond(star, starColor, starSize, starSize * starThinness, 11);
            NewSquare(star, glintColor, coreSize, 45f, 12);
            for (int j = 0; j < glintsPerStar; j++)
            {
                float angle = (j + 0.5f) * Mathf.PI * 2f / glintsPerStar;
                Transform glint = NewSquare(star, glintColor, glintSize, 45f, 10);
                glint.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * glintDistance;
                glints.Add(glint);
            }
            for (int j = 0; j < dotsPerStar; j++) NewSquare(NewItem("Dot", group), dotColor, dotSize, 45f, 10);
        }
        return group;
    }

    private static void NewDiamond(Transform parent, Color color, float width, float height, int order)
    {
        Transform holder = new GameObject("Ray").transform;
        holder.SetParent(parent, false);
        holder.localScale = new Vector3(width, height, 1f);
        NewSquare(holder, color, Mathf.Sqrt(0.5f), 45f, order);
    }

    private Transform NewItem(string name, Transform group)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(group, false);
        orbit.Add(item);
        return item;
    }

    private static Transform NewSquare(Transform parent, Color color, float size, float angle, int order)
    {
        var part = new GameObject("Square", typeof(SpriteRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        part.transform.localScale = Vector3.one * size;
        var sprite = part.GetComponent<SpriteRenderer>();
        sprite.sprite = ProceduralSprites.Square;
        sprite.color = color;
        sprite.sortingOrder = order;
        return part.transform;
    }


    private Transform Root => transform.parent != null ? transform.parent : transform;

    private Vector3 AboveHead(float height, float gap)
    {
        Vector3 feet = transform.parent != null ? transform.parent.TransformPoint(basePosition) : basePosition;
        return feet + transform.up * ((Root.position.y + height - feet.y) / transform.up.y + gap);
    }

    private float HeadHeight()
    {
        float top = float.NegativeInfinity;
        foreach (var part in GetComponentsInChildren<SpriteRenderer>())
            top = Mathf.Max(top, part.bounds.max.y);
        return float.IsNegativeInfinity(top) ? 1f : top - Root.position.y;
    }
}
