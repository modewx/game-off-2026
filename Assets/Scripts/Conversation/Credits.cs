using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Credits : MonoBehaviour
{
    [SerializeField] SongLyrics lyrics;
    [SerializeField] Song song;
    [SerializeField] StarField stars;
    [SerializeField] CanvasGroup group;
    [SerializeField] float blackSeconds = 1.5f;
    [SerializeField] float starSeconds = 2.5f;
    [SerializeField] string nextScene = "StartScreen";

    private static Credits instance;
    private bool rolling;

    private static bool Skipped => Keyboard.current != null
        && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);

    void Awake() => instance = this;

    public static void Roll()
    {
        if (instance == null) Debug.LogWarning("No Credits in the scene.");
        else if (!instance.rolling) instance.StartCoroutine(instance.Rolling());
    }

    private IEnumerator Rolling()
    {
        rolling = true;
        CharacterTime.SetState(TimeState.Paused);
        ScreenFade.To(1f, blackSeconds);
        yield return new WaitForSecondsRealtime(blackSeconds);
        stars.gameObject.SetActive(true);
        lyrics.Play(song);
        yield return new WaitWhile(() => lyrics.Playing && !Skipped);
        stars.Die(starSeconds);
        for (float t = 0f; t < starSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / starSeconds;
            yield return null;
        }
        group.alpha = 0f;
        if (string.IsNullOrEmpty(nextScene)) yield break;
        Time.timeScale = 1f;
        CharacterTime.SetState(TimeState.Running);
        SceneManager.LoadScene(nextScene);
    }
}
