using UnityEngine;

// 1 when the player has taken this song, on this day or any before it. Else 0.
[CreateAssetMenu(menuName = "Rules/Player Check/Has Song")]
public class PlayerHasSong : PlayerCheck
{
    [SerializeField] Song song;

    public override float Measure(Transform target) =>
        song != null && Player.Runner != null && Player.Runner.progress.Has(BubbleType.Song, song.Id) ? 1f : 0f;

    public override bool Rewinds => false; // what was taken stays taken
}
