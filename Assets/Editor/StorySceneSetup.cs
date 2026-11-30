using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Gets StoryComplexScene ready for the story graph: adds the navigation points it's missing and sets the clock the
// graph is written for. A point that already exists is left where it is, so move them freely and run this again.
internal static class StorySceneSetup
{
    // Measured on the NavMesh for the audience and throne spots; each is snapped to the NavMesh here.
    private static readonly (string Name, Vector3 At)[] k_Placed =
    {
        ("P1_King_Throne", new Vector3(-8.90f, 2.17f, -0.60f)),
        ("P1_Queen_Throne", new Vector3(-8.90f, 2.17f, 0.60f)),
        ("P1_King_StairsTop", new Vector3(-6.30f, 1.35f, 0f)),
        ("P1_Visitor_BelowStairs", new Vector3(-3.80f, 0.72f, 0f)),
        ("P1_Chancellor_Waiting", new Vector3(-2.80f, 0.48f, 0.70f)),
        ("P1_Commander_ByKing", new Vector3(-6.40f, 1.42f, 1.30f)),
        ("P1_Chancellor_AtTreasurerSpot", new Vector3(-6.60f, 0.43f, 8.00f)),
    };

    // Spots beside another: (new point, the point it's next to, how far). In order, since some are next to new ones.
    private static readonly (string Name, string Beside, float Distance)[] k_Beside =
    {
        ("P1_Commander_ByKing_B", "P1_Commander_ByKing", 1.3f),
        ("P1_Visitor_BelowStairs_B", "P1_Visitor_BelowStairs", 1.3f),
        ("P1_Chancellor_AtTreasurerSpot_B", "P1_Chancellor_AtTreasurerSpot", 1.3f),
        ("Bern_Main_NorthTable_Left_B", "Bern_Main_NorthTable_Left", 1.3f),
        ("Bern_Main_NorthTable_Right_B", "Bern_Main_NorthTable_Right", 1.3f),
        ("Bern_Main_SouthTable_Right_B", "Bern_Main_SouthTable_Right", 1.3f),
        ("Bern_Main_SouthTable_Right_C", "Bern_Main_SouthTable_Right", 1.3f),
        ("Bern_Gallery_Middle_Right_B", "Bern_Gallery_Middle_Right", 1.3f),
        ("Bern_Main_Carpet_North_B", "Bern_Main_Carpet_North", 1.3f),
        ("Bern_Main_Carpet_Center_B", "Bern_Main_Carpet_Center", 1.3f),
        ("Bern_Main_BetweenTables_Left_B", "Bern_Main_BetweenTables_Left", 1.3f),
        ("Bern_Main_BetweenTables_Right_B", "Bern_Main_BetweenTables_Right", 1.3f),
        ("Bern_Main_UnderGallery_NorthDoor_Left_B", "Bern_Main_UnderGallery_NorthDoor_Left", 1.3f),
        ("Bern_Gallery_Bathroom_Right", "Bern_Gallery_SouthDoor_Right", 1.3f),
        ("Bern_Gallery_Bathroom_Right_B", "Bern_Gallery_Bathroom_Right", 1.3f),
        ("Bern_Main_KingsRoom", "Bern_Main_SouthDoor_Left", 1.3f),
        ("Story_Devil_Intro", "Main Character", 1.8f),
    };

    [MenuItem("Tools/Rules/Set Up Story Scene")]
    private static void SetUp()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != StoryGraphBuilder.ScenePath)
        {
            Debug.LogError($"[Story] Open {StoryGraphBuilder.ScenePath} outside Play mode first.");
            return;
        }

        var points = Object.FindObjectsByType<NavigationTarget>(FindObjectsInactive.Include)
            .GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First().transform);
        Transform parent = points.TryGetValue("Bern_Main_Carpet_North", out Transform known) ? known.parent : null;

        // The Devil starts each day at the player's side, so the player is a point too.
        var player = Object.FindAnyObjectByType<ConversationRunner>();
        if (player == null)
        {
            Debug.LogError("[Story] The scene has no player (ConversationRunner).");
            return;
        }
        if (!points.ContainsKey(player.name))
        {
            Undo.AddComponent<NavigationTarget>(player.gameObject);
            points[player.name] = player.transform;
        }

        var added = new List<string>();
        foreach ((string name, Vector3 at) in k_Placed)
        {
            if (points.ContainsKey(name)) continue;
            Vector3 spot = NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) ? hit.position : at;
            if (spot == at) Debug.LogWarning($"[Story] {name} is off the NavMesh at {at}: move it.");
            points[name] = Create(name, spot, parent);
            added.Add($"{name} {points[name].position}");
        }
        foreach ((string name, string beside, float distance) in k_Beside)
        {
            if (points.ContainsKey(name)) continue;
            if (!points.TryGetValue(beside, out Transform next))
            {
                Debug.LogError($"[Story] The scene has no \"{beside}\" to put {name} beside.");
                continue;
            }
            if (!TryFindBeside(next.position, distance, points.Values, out Vector3 spot))
            {
                spot = next.position + new Vector3(distance, 0f, 0f);
                Debug.LogWarning($"[Story] Found no free NavMesh spot beside {beside}; {name} is at {spot}: move it.");
            }
            points[name] = Create(name, spot, parent);
            added.Add($"{name} {spot}");
        }
        foreach (string name in added.Select(a => a.Split(' ')[0])) NavigationTargetAssets.FindOrCreate(name);
        NavigationTargetAssets.FindOrCreate(player.name);

        var clock = Object.FindAnyObjectByType<AdvancingClock>();
        Set(clock, "secondsPerHour", p => p.floatValue = StoryGraphBuilder.SecondsPerHour);
        Set(clock, "startHour", p => p.intValue = StoryGraphBuilder.FirstHour);
        Set(clock, "endHour", p => p.intValue = StoryGraphBuilder.LastHour);
        Set(player, "state.caughtResetSeconds", p => { if (p.floatValue <= 0f) p.floatValue = 4f; });

        Role[] present = Object.FindObjectsByType<NpcSchedule>(FindObjectsInactive.Exclude).Select(npc => npc.role).ToArray();
        Role[] needed =
        {
            Role.King, Role.Queen, Role.Knight, Role.Princess, Role.Priest, Role.Commander, Role.Chancellor, Role.Treasurer,
            Role.Duchess, Role.Inquisitor, Role.RedBaron, Role.Devil,
        };
        foreach (Role role in needed)
        {
            int count = present.Count(r => r == role);
            if (count != 1) Debug.LogWarning($"[Story] The scene has {count} active characters with the role {role}; the story needs 1.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Story] Story scene set up and saved: clock {StoryGraphBuilder.FirstHour}-{StoryGraphBuilder.LastHour} at " +
                  $"{StoryGraphBuilder.SecondsPerHour} s an hour, {added.Count} navigation points added." +
                  (added.Count > 0 ? "\n" + string.Join("\n", added) : ""));
    }

    private static Transform Create(string name, Vector3 at, Transform parent)
    {
        var point = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(point, "Add navigation point");
        point.transform.SetParent(parent, true);
        point.transform.position = at;
        point.AddComponent<NavigationTarget>();
        return point.transform;
    }

    // A spot about this far away that a character can walk to straight from there, on the same floor and clear of others.
    private static bool TryFindBeside(Vector3 from, float distance, IEnumerable<Transform> taken, out Vector3 spot)
    {
        spot = default;
        if (!NavMesh.SamplePosition(from, out NavMeshHit start, 1.5f, NavMesh.AllAreas)) return false;
        var path = new NavMeshPath();
        foreach (float radius in new[] { distance, distance * 0.8f, distance * 1.3f, distance * 1.7f })
        for (int step = 0; step < 16; step++)
        {
            float angle = step * Mathf.PI / 8f;
            Vector3 candidate = start.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.35f, NavMesh.AllAreas)) continue;
            if (Mathf.Abs(hit.position.y - start.position.y) > 0.4f) continue;
            if (taken.Any(other => Flat(other.position, hit.position) < 0.8f && Mathf.Abs(other.position.y - hit.position.y) < 1.5f)) continue;
            if (!NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            if (Length(path) > radius * 1.5f) continue; // round a table or a wall
            spot = hit.position;
            return true;
        }
        return false;
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    private static float Length(NavMeshPath path)
    {
        float length = 0f;
        for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        return length;
    }

    private static void Set(Object target, string property, System.Action<SerializedProperty> change)
    {
        if (target == null)
        {
            Debug.LogError($"[Story] The scene is missing the object that holds {property}.");
            return;
        }
        var serialized = new SerializedObject(target);
        SerializedProperty found = serialized.FindProperty(property);
        if (found == null)
        {
            Debug.LogError($"[Story] {target.GetType().Name} has no field {property}.");
            return;
        }
        change(found);
        serialized.ApplyModifiedProperties();
    }
}
