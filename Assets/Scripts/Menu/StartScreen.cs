using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// shows the title art until a key is pressed, then loads the game. waits for FMOD's banks first (they download on the
// web), so the game scene's emitters find their events, and the key press is the gesture browsers want before audio
[RequireComponent(typeof(Camera))]
public class StartScreen : MonoBehaviour
{
    [SerializeField] string gameScene = "StoryComplexScene";
    [SerializeField] SpriteRenderer art;
    [SerializeField] TMP_Text prompt;
    [SerializeField] float pulseSpeed = 1.2f;

    private Camera cam;
    private Bounds bounds;
    private AsyncOperation loading;

    private static bool Pressed => Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
        || Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame || Gamepad.current.buttonSouth.wasPressedThisFrame);

    void Start()
    {
        cam = GetComponent<Camera>();
        bounds = art.bounds;
    }

    void Update()
    {
        Fit();
        bool ready = RuntimeManager.HaveAllBanksLoaded;
        prompt.alpha = loading != null ? 1f : ready ? Mathf.Lerp(0.25f, 1f, Mathf.PingPong(Time.time * pulseSpeed, 1f)) : 0f;
        if (ready && loading == null && Pressed) loading = SceneManager.LoadSceneAsync(gameScene);
    }

    // TODO(human): size the camera so the art suits any screen aspect (the web build can be 16:9, 4:3 or free)
    private void Fit()
    {
        cam.transform.position = new Vector3(bounds.center.x, bounds.center.y, cam.transform.position.z);
        cam.orthographicSize = bounds.extents.y;
    }
}
