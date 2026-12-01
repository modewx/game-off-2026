using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class Intro : MonoBehaviour
{
    [SerializeField] SongLyrics lyrics;
    [SerializeField] Song song;
    [SerializeField] StarField stars;
    [SerializeField] CanvasGroup group;
    [Tooltip("Once the text is gone, the screen stays black this long (the stars fade out meanwhile, if any). 0: straight on.")]
    [SerializeField, FormerlySerializedAs("starSeconds")] float blackSeconds = 2.5f;
    [Tooltip("Then the black fades to the game over this long.")]
    [SerializeField] float fadeSeconds = 1.5f;

    IEnumerator Start()
    {
        ScreenFade.To(1f);
        CharacterTime.SetState(TimeState.Frozen); // frozen, not paused: GameMix low-passes the music under it, like the pause menu
        lyrics.Play(song);
        yield return new WaitWhile(() => lyrics.Playing);
        if (stars != null) stars.Die(blackSeconds);
        for (float t = 0f; t < blackSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / blackSeconds;
            yield return null;
        }
        CharacterTime.SetState(TimeState.Running);
        ScreenFade.To(0f, fadeSeconds);
        Destroy(gameObject);
    }
}
