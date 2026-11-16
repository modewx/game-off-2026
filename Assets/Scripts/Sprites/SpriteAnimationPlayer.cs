using UnityEngine;

[ExecuteAlways]
public class SpriteAnimationPlayer : MonoBehaviour
{
  [SerializeField] private float speed = 1f;
  private Sprite sprite;
  private float time = 0f;
  private bool isPlaying = false;
  private bool loop = false;
  private int currentFrame = 0;


  // Start is called once before the first execution of Update after the MonoBehaviour is created
  void Start()
  {
    sprite = GetComponent<Sprite>();
  }

  // Update is called once per frame
  void Update()
  {
    // Skip playback if the animation is not looping and it is already done.
    if (!loop && currentFrame >= sprite.spec.frameCount - 1)
    {
      isPlaying = false;
    }

    if (!isPlaying) return;

    time += Time.deltaTime;
    currentFrame = (int)Mathf.Floor(time * sprite.spec.fps * speed);
    if (loop)
    {
      currentFrame %= sprite.spec.frameCount;
    }

    var material = GetComponent<MeshRenderer>().sharedMaterial;
    material.SetFloat("_FrameIndex", currentFrame);
  }

  public void Play(bool loop = false)
  {
    this.loop = loop;
    Reset();
    isPlaying = true;
  }
  public void Stop()
  {
    // TODO: this has an interesting edge case where after called it doesn't
    // visually reset the sprite to the first frame because isPlaying = false
    // prevents the update loop to be executed. Maybe this should be something
    // like requestStop that allows 1 more frame to be rendered.
    Reset();
    isPlaying = false;
  }

  public void Resume()
  {
    isPlaying = true;
  }

  public void Pause()
  {
    isPlaying = false;
  }

  public void Reset()
  {
    time = 0f;
    currentFrame = 0;
  }
}
