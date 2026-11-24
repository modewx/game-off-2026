using System.Collections.Generic;
using UnityEngine;

// Which NPCs walk on the NavMesh, for Execute Schedule's NavMesh Settings. A role listed here doesn't: its NavMeshAgent is
// turned off and it's placed exactly at its Start Location and Destination, e.g. the Devil. Every other role walks.
// Read each time an NPC starts a Schedule Entry, so a change applies from its next entry.
[CreateAssetMenu(menuName = "Rules/NPC NavMesh Settings")]
public class NpcNavMeshSettings : ScriptableObject
{
    [SerializeField] List<Role> withoutNavMesh = new();

    public bool UsesNavMesh(Role role) => !withoutNavMesh.Contains(role);

    // In the editor, a change made in Play mode stays in the asset afterwards, as with any ScriptableObject.
    public void SetUsesNavMesh(Role role, bool uses)
    {
        withoutNavMesh.Remove(role);
        if (!uses) withoutNavMesh.Add(role);
    }
}
