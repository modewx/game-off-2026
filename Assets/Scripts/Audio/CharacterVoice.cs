using FMODUnity;
using UnityEngine;

// a character's conversation grunts, coloured by its InternalState's emotion
public class CharacterVoice : MonoBehaviour
{
    [SerializeField] EventReference convStart, convEnd;

    private InternalState state;

    void Awake() => state = GetComponent<InternalState>();

    public static CharacterVoice Of(Component npc) => npc != null && npc.TryGetComponent(out CharacterVoice voice) ? voice : null;

    private EmotionalState Emotion =>
        state != null && state.data.variableDeFelicidad != EmotionalState.NoValue ? state.data.variableDeFelicidad : EmotionalState.Neutral;

    // its labels are named as EmotionalState's
    public void Greet() => Sfx.Play(convStart, transform.position, "Emotion", Emotion.ToString());

    // lost: the song cost coherence
    public void Farewell(bool lost = false) => Sfx.Play(convEnd, transform.position, "ConvEnd", EndLabel(Emotion, lost));

    // moods added later end on a good note unless listed here
    private static string EndLabel(EmotionalState emotion, bool lost) =>
        lost || emotion is EmotionalState.Sad or EmotionalState.Angry ? "Negative" : "Positive";
}
