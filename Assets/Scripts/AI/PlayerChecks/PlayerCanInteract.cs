using UnityEngine;

// 1 when the player could press Q on the target: within the runner's Listen Radius and, for an NPC, ready to interact
// (arrived, with the conversation's other speakers there). A place (At) only needs the distance. Else 0.
[CreateAssetMenu(menuName = "Rules/Player Check/Can Interact")]
public class PlayerCanInteract : PlayerCheck
{
    public override float Measure(Transform target)
    {
        if (target == null || Player.Runner == null) return 0f;
        if (Vector3.Distance(Player.Transform.position, target.position) > Player.Runner.ListenRadius) return 0f;
        return target.TryGetComponent(out InternalState npc) && npc.data.interactState != InteractState.ReadyToInteract ? 0f : 1f;
    }
}
