using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using Unity.Behavior;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Gets StoryComplexScene ready for the story graphs: bakes its NavMesh, adds the navigation points it's missing, sets
// the clock they're written for, gives each character its graph (rebuild them first) and puts everyone where their day
// begins. A point that already exists is left where it is, so move them freely and run this again.
internal static class StorySceneSetup
{
    // Placed so the talk reads on screen: in the open, not behind the throne, a pillar, a door or another speaker. Each
    // is snapped to the NavMesh. The story scene also moves four of the level's own points for the same reason:
    // BetweenTables_Left and _Right, NorthTable_Right and UnderGallery_NorthDoor_Left (and the _B beside each).
    private static readonly (string Name, Vector3 At)[] k_Placed =
    {
        ("P1_King_Throne", new Vector3(-6.45f, 1.39f, -0.60f)),
        ("P1_Queen_Throne", new Vector3(-6.50f, 1.41f, 0.35f)),
        ("P1_King_StairsTop", new Vector3(-6.00f, 1.34f, -0.10f)),
        ("P1_Visitor_BelowStairs", new Vector3(-3.80f, 0.70f, 0f)),
        ("P1_Chancellor_Waiting", new Vector3(-2.60f, 0.48f, -1.10f)),
        ("P1_Commander_ByKing", new Vector3(-6.45f, 1.42f, 1.30f)),
        ("P1_Commander_ByKing_B", new Vector3(-5.10f, 1.10f, 1.30f)),
        ("P1_Chancellor_AtTreasurerSpot", new Vector3(-6.50f, 0.43f, 8.70f)), // under the right gallery
        ("P1_Chancellor_AtTreasurerSpot_B", new Vector3(-5.20f, 0.43f, 8.70f)),
        ("Story_Player_Start", new Vector3(8.00f, 0.48f, 0.30f)), // at the entrance, clear of its arch
        ("Story_Devil_Intro", new Vector3(6.70f, 0.47f, 1.10f)),
        ("Story_Knight_Alone", new Vector3(2.20f, 0.47f, 2.30f)), // in sight of the gossip, clear of the dancers
        ("Story_Knight_Alone_B", new Vector3(3.50f, 0.47f, 2.30f)),
        // Below the stairs, for those who come to hear the speech.
        ("Story_Crowd_1", new Vector3(-3.40f, 0.50f, -1.60f)), ("Story_Crowd_2", new Vector3(-3.40f, 0.50f, -0.40f)),
        ("Story_Crowd_3", new Vector3(-3.40f, 0.50f, 0.80f)), ("Story_Crowd_4", new Vector3(-3.40f, 0.50f, 2.00f)),
        ("Story_Crowd_5", new Vector3(-2.10f, 0.50f, -1.10f)), ("Story_Crowd_6", new Vector3(-2.10f, 0.50f, 0.20f)),
        ("Story_Crowd_7", new Vector3(-2.10f, 0.50f, 1.50f)),
        // Round the entrance, where the Devil heads off a jester who walked away from the Red Baron.
        ("Story_Ambush_Hall", new Vector3(3.60f, 0.45f, -0.30f)), ("Story_Ambush_North", new Vector3(6.60f, 0.45f, -2.80f)),
        ("Story_Ambush_South", new Vector3(6.60f, 0.45f, 2.80f)),
    };

    // The dance goes round this circle on the open floor, its spots in order round it.
    private static readonly Vector3 k_RingCenter = new(1.60f, 0.45f, -0.10f);
    private const float k_RingRadius = 2.4f; // nine spots about 1.6 m apart

    // Where the Devil appears, from the jester it's carried by: to the side the camera sees clear, with his feet at
    // the jester's.
    private static readonly Vector3 k_DevilBeside = new(-0.50f, -0.56f, 0.80f);

    // Where each character's day begins, so the first hour's talks can start at once. The player's is the entrance.
    private static readonly (Role Role, string Spot)[] k_Starts =
    {
        (Role.King, "P1_King_Throne"), (Role.Queen, "P1_Queen_Throne"), (Role.Commander, "P1_Commander_ByKing"),
        (Role.Priest, "P1_Visitor_BelowStairs"), (Role.Chancellor, "P1_Chancellor_Waiting"),
        (Role.Treasurer, "P1_Chancellor_AtTreasurerSpot"), (Role.Knight, "Bern_Main_SouthTable_Right"),
        (Role.Princess, "Bern_Main_SouthTable_Right_B"), (Role.Duchess, "Bern_Main_SouthTable_Right_C"),
        (Role.Inquisitor, "Bern_Main_NorthStatue_Left"), (Role.RedBaron, "Bern_Main_Carpet_Center"),
        (Role.Devil, "Story_Devil_Intro"),
    };

    private const string k_NavMeshFolder = "Assets/Scenes/StoryComplexScene";

    // Spots beside another: (new point, the point it's next to, how far). In order, since some are next to new ones.
    private static readonly (string Name, string Beside, float Distance)[] k_Beside =
    {
        ("P1_Visitor_BelowStairs_B", "P1_Visitor_BelowStairs", 1.3f),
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
    };

    [MenuItem("Tools/Rules/Set Up Story Scene")]
    private static void SetUp()
    {
        Scene scene = SceneManager.GetActiveScene();
        // Only with the story scene alone: points and characters are looked for in every open scene.
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != StoryGraphBuilder.ScenePath
            || SceneManager.sceneCount > 1)
        {
            Debug.LogError($"[Story] Open {StoryGraphBuilder.ScenePath} on its own, outside Play mode, first.");
            return;
        }

        if (!BakeNavMesh()) return; // first: new points are snapped to it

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
        var ring = Enumerable.Range(0, StoryGraphBuilder.RingSpots).Select(i =>
        {
            float angle = i * 2f * Mathf.PI / StoryGraphBuilder.RingSpots;
            return (StoryGraphBuilder.RingSpot(i), k_RingCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * k_RingRadius);
        });
        if (!points.ContainsKey(StoryGraphBuilder.DevilBeside))
        {
            Vector3 at = player.transform.position + k_DevilBeside;
            points[StoryGraphBuilder.DevilBeside] = Create(StoryGraphBuilder.DevilBeside, at, player.transform);
            added.Add($"{StoryGraphBuilder.DevilBeside} {at}");
        }
        foreach ((string name, Vector3 at) in k_Placed)
        {
            if (points.ContainsKey(name)) continue;
            bool onMesh = NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas);
            Vector3 spot = onMesh ? hit.position : at;
            if (!onMesh) Debug.LogWarning($"[Story] {name} is off the NavMesh at {at}: move it.");
            points[name] = Create(name, spot, parent);
            added.Add($"{name} {points[name].position}");
        }
        // the ring is laid out whole every time, so changing its size or number of spots moves the ones already there
        foreach ((string name, Vector3 at) in ring)
        {
            bool onMesh = NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas);
            Vector3 spot = onMesh ? hit.position : at;
            if (!onMesh) Debug.LogWarning($"[Story] {name} is off the NavMesh at {at}: move it.");
            if (!points.TryGetValue(name, out Transform point)) points[name] = Create(name, spot, parent);
            else if (Vector3.Distance(point.position, spot) > 0.01f)
            {
                Undo.RecordObject(point, "Story ring");
                point.position = spot;
            }
            else continue;
            added.Add($"{name} {spot}");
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

        NpcSchedule[] present = Object.FindObjectsByType<NpcSchedule>(FindObjectsInactive.Exclude);
        int graphs = 0;
        foreach (Role role in StoryGraphBuilder.Cast)
        {
            NpcSchedule[] playing = present.Where(npc => npc.role == role).ToArray();
            if (playing.Length != 1)
                Debug.LogWarning($"[Story] The scene has {playing.Length} active characters with the role {role}; the story needs 1.");
            var graph = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(StoryGraphBuilder.GraphPath(role));
            if (graph == null)
            {
                Debug.LogError($"[Story] No graph at {StoryGraphBuilder.GraphPath(role)}. Run Tools > Rules > Rebuild Story Graph.");
                continue;
            }
            foreach (NpcSchedule npc in playing)
            {
                if (!npc.TryGetComponent(out BehaviorGraphAgent agent))
                {
                    Debug.LogError($"[Story] {npc.name} has no BehaviorGraphAgent.", npc);
                    continue;
                }
                if (agent.Graph != graph)
                {
                    Undo.RecordObject(agent, "Set story graph");
                    agent.Graph = graph;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
                    EditorUtility.SetDirty(agent);
                }
                graphs++;
            }
        }

        if (points.TryGetValue("Story_Player_Start", out Transform entrance)) PutAt(player.transform, entrance);
        foreach ((Role role, string spot) in k_Starts)
        {
            if (!points.TryGetValue(spot, out Transform start))
            {
                Debug.LogError($"[Story] The scene has no \"{spot}\" for the {role} to start at.");
                continue;
            }
            foreach (NpcSchedule npc in present.Where(npc => npc.role == role)) PutAt(npc.transform, start);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Story] Story scene set up and saved: clock {StoryGraphBuilder.FirstHour}-{StoryGraphBuilder.LastHour} at " +
                  $"{StoryGraphBuilder.SecondsPerHour} s an hour, {graphs} characters on their graphs, " +
                  $"{added.Count} navigation points added." + (added.Count > 0 ? "\n" + string.Join("\n", added) : ""));
    }

    // The camera's clip zones are boxes over the side halls. Baked in as walls they cut those halls off from the rest
    // of the floor, so characters stopped at their edges or went up to the gallery instead. They're left out of the bake,
    // and the story scene keeps a NavMesh of its own, so scenes that share the old one stay as they are.
    private static bool BakeNavMesh()
    {
        var surface = Object.FindAnyObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            Debug.LogError("[Story] The scene has no NavMeshSurface to bake.");
            return false;
        }
        foreach (ClipZone zone in Object.FindObjectsByType<ClipZone>(FindObjectsInactive.Include))
        {
            if (!zone.TryGetComponent(out NavMeshModifier modifier)) modifier = Undo.AddComponent<NavMeshModifier>(zone.gameObject);
            modifier.ignoreFromBuild = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(modifier);
            EditorUtility.SetDirty(modifier);
        }
        Undo.RecordObject(surface, "Bake the story NavMesh");
        surface.BuildNavMesh();
        if (!AssetDatabase.IsValidFolder(k_NavMeshFolder)) AssetDatabase.CreateFolder("Assets/Scenes", "StoryComplexScene");
        AssetDatabase.CreateAsset(surface.navMeshData, $"{k_NavMeshFolder}/NavMesh-Story.asset");
        PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        EditorUtility.SetDirty(surface);
        return true;
    }

    // Only X and Z move: the height stays as it's set, unless the spot is on another level.
    private static void PutAt(Transform who, Transform spot)
    {
        float rise = FloorAt(spot.position) - FloorAt(who.position);
        float height = who.position.y + (Mathf.Abs(rise) > 0.1f ? rise : 0f);
        Undo.RecordObject(who, "Story start position");
        who.position = new Vector3(spot.position.x, height, spot.position.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(who);
    }

    private static float FloorAt(Vector3 at) => NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) ? hit.position.y : at.y;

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
