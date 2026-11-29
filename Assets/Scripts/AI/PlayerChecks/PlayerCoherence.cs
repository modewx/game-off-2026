using UnityEngine;

// The player's coherence, which drops each time a wrong song is sung in the song menu.
[CreateAssetMenu(menuName = "Rules/Player Check/Coherence")]
public class PlayerCoherence : PlayerCheck
{
    public override float Measure(Transform target) => Player.Songs != null ? Player.Songs.Coherence : 0f;

    public override bool Rewinds => Player.Rewind != null && Player.Rewind.RefillsCoherence;
}
