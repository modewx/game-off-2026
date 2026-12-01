using System.Collections;
using UnityEngine;

public class Intro : MonoBehaviour
{
    [SerializeField] SongLyrics lyrics;
    [SerializeField] Song song;
    [SerializeField] StarField stars;
    [SerializeField] CanvasGroup group;
    [SerializeField] float starSeconds = 2.5f;
    [SerializeField] float fadeSeconds = 1.5f;

    IEnumerator Start()
    {
        ScreenFade.To(1f);
        CharacterTime.SetState(TimeState.Paused);
        lyrics.Play(song);
        yield return new WaitWhile(() => lyrics.Playing);
        stars.Die(starSeconds);
        for (float t = 0f; t < starSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / starSeconds;
            yield return null;
        }
        CharacterTime.SetState(TimeState.Running);
        ScreenFade.To(0f, fadeSeconds);
        Destroy(gameObject);
    }
}
