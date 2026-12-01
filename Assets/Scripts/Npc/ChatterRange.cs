using UnityEngine;

// on Main Character, next to its ConversationRunner: how far from the player idle chatter bubbles still show
public class ChatterRange : MonoBehaviour
{
    [Tooltip("Auto bubbles of NPCs farther than this from the player are gone. 0: no limit.")]
    [SerializeField] float maxDistance = 10f;
    [Tooltip("The last stretch before Max Distance, where auto bubbles fade out (and back in the same way). The NPC keeps chattering while faded.")]
    [SerializeField] float margin = 5f;

    // 1 up to Max Distance - Margin, 0 at Max Distance, a straight fade between
    public float Opacity(Vector3 position)
    {
        float distance = Vector3.Distance(transform.position, position);
        if (maxDistance <= 0f || distance <= maxDistance - margin) return 1f;
        return Mathf.InverseLerp(maxDistance, maxDistance - margin, distance);
    }
}
