using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Re-applies main's scene changes on top of the merged room build:
/// one keycard, NavMesh agents + elf models on the TAs, and a baked NavMesh.
/// Menu: Tools > Escape The Testing Center > Apply Main Scene Fixes
/// </summary>
public static class SceneMergeFixes
{
    private const ulong MainKeycardFileId = 12131337; // the keycard main kept
    private const string ElfPrefabPath = "Assets/Character_Elf/Prefab/Character_Elf.prefab";
    private const string NavMeshAssetPath = "Assets/Navigation/MainNavMesh.asset";

    [MenuItem("Tools/Escape The Testing Center/Apply Main Scene Fixes")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", "Stop Play mode first, then run this again.", "OK");
            return;
        }

        var log = new List<string>();
        FixKeycards(log);
        FixTAs(log);
        BakeNavMesh(log);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Main scene fixes applied:\n- " + string.Join("\n- ", log));
    }

    private static void FixKeycards(List<string> log)
    {
        var cards = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == "Keycard") cards.Add(t.gameObject);
        if (cards.Count <= 1) { log.Add($"Keycards: {cards.Count} found, nothing to delete"); return; }

        GameObject keep = cards[0];
        foreach (var c in cards)
            if (GlobalObjectId.GetGlobalObjectIdSlow(c).targetObjectId == MainKeycardFileId) { keep = c; break; }

        int removed = 0;
        foreach (var c in cards)
        {
            if (c == keep) continue;
            Undo.DestroyObjectImmediate(c);
            removed++;
        }
        log.Add($"Keycards: kept 1 at {keep.transform.position}, deleted {removed}");
    }

    private static void FixTAs(List<string> log)
    {
        var elf = AssetDatabase.LoadAssetAtPath<GameObject>(ElfPrefabPath);
        foreach (var ta in Object.FindObjectsByType<TAController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            GameObject go = ta.gameObject;

            var agent = go.GetComponent<NavMeshAgent>();
            if (agent == null) agent = Undo.AddComponent<NavMeshAgent>(go);
            Undo.RecordObject(agent, "TA agent");
            agent.radius = 0.5f;
            agent.height = 2f;
            agent.baseOffset = -3f;
            agent.speed = 2f;
            agent.angularSpeed = 360f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.35f;
            agent.avoidancePriority = 50;

            // main hides the capsule and shows the elf model instead
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) { Undo.RecordObject(mr, "TA renderer"); mr.enabled = false; }

            bool hasElf = false;
            foreach (Transform child in go.transform) if (child.name.StartsWith("Character_Elf")) hasElf = true;
            if (!hasElf && elf != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(elf, go.transform);
                Undo.RegisterCreatedObjectUndo(model, "TA model");
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 0.33f;
            }
            log.Add($"{go.name}: NavMeshAgent set up" + (hasElf ? "" : ", elf model added"));
        }
    }

    private static void BakeNavMesh(List<string> log)
    {
        var surface = Object.FindAnyObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            var go = new GameObject("TA Navigation Surface");
            Undo.RegisterCreatedObjectUndo(go, "NavMesh surface");
            surface = go.AddComponent<NavMeshSurface>();
        }

        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.ignoreNavMeshAgent = true;
        surface.ignoreNavMeshObstacle = true;
        surface.minRegionArea = 2f;

        surface.BuildNavMesh();

        // save the baked data as an asset so it's kept with the scene
        if (AssetDatabase.LoadAssetAtPath<Object>(NavMeshAssetPath) != null) AssetDatabase.DeleteAsset(NavMeshAssetPath);
        AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAssetPath);
        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(surface);
        log.Add("NavMesh baked around the new walls and desks");
    }

    [MenuItem("Tools/Escape The Testing Center/Bigger TAs + Outage Ambience")]
    public static void MakeTAsBigger()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var ta in Object.FindObjectsByType<TAController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(ta.transform, "Bigger TA");
            Undo.RecordObject(ta, "Bigger TA");
            // about 5.5 m tall, close to the player's size
            ta.transform.localScale = Vector3.one * 2.75f;
            ta.eyeHeight = 2.5f;
            ta.catchDistance = 2.5f;
            Vector3 p = ta.transform.position;
            ta.transform.position = new Vector3(p.x, 1f + 2.75f, p.z); // feet on the floor (y = 1)
        }
        var outage = Object.FindAnyObjectByType<PowerOutageController>();
        if (outage != null && outage.GetComponent<OutageAmbience>() == null)
            Undo.AddComponent<OutageAmbience>(outage.gameObject).power = outage;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("TAs scaled up to about 5.5 m tall, outage ambience added.");
    }

    [MenuItem("Tools/Escape The Testing Center/Fix TAs, Keycard On TA Desk, More Batteries")]
    public static void FixTAsKeycardBatteries()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        var log = new List<string>();

        // 1) TAs were sunk under the floor: stand them on the NavMesh, feet on the ground
        foreach (var ta in Object.FindObjectsByType<TAController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var agent = ta.GetComponent<NavMeshAgent>();
            if (agent != null) { Undo.RecordObject(agent, "TA offset"); agent.baseOffset = 1f; }
            foreach (Transform child in ta.transform)
                if (child.name.StartsWith("Character_Elf"))
                {
                    Undo.RecordObject(child, "TA model");
                    child.localPosition = new Vector3(0f, -1f, 0f);
                    child.localScale = Vector3.one * 1.1f; // fill the TA collider
                }
            log.Add($"{ta.name}: standing on the floor");
        }

        // 2) keycard on the north (front) TA desk
        GameObject card = GameObject.Find("Keycard");
        Renderer deskTop = FindDeskTop("North Teaching Assistant Station");
        if (card != null && deskTop != null)
        {
            Bounds b = deskTop.bounds;
            bool alongX = b.size.x >= b.size.z;
            Vector3 p = b.center + (alongX ? Vector3.right * b.extents.x * 0.45f : Vector3.forward * b.extents.z * 0.45f);
            Undo.RecordObject(card.transform, "Move keycard");
            card.transform.SetParent(null, true);
            card.transform.position = new Vector3(p.x, b.max.y + 0.03f, p.z);
            log.Add($"Keycard moved to the north TA desk at {card.transform.position}");
        }
        else log.Add("Keycard or north TA desk not found, keycard not moved");

        // 3) more batteries, spread over desk ends
        var batteries = new List<BatteryPickup>(Object.FindObjectsByType<BatteryPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        if (batteries.Count > 0)
        {
            var taken = new List<Vector3>();
            foreach (var bp in batteries) taken.Add(bp.transform.position);
            foreach (var f in Object.FindObjectsByType<FusePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) taken.Add(f.transform.position);
            foreach (var bb in Object.FindObjectsByType<BreakerBox>(FindObjectsInactive.Include, FindObjectsSortMode.None)) taken.Add(bb.transform.position);
            if (card != null) taken.Add(card.transform.position);

            var desks = new List<Bounds>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLower();
                if (!(n.StartsWith("td") || n.Contains("table_new"))) continue;
                Bounds db = r.bounds;
                if (db.size.x > 12f || db.size.z > 12f || db.size.y > 3f) continue;
                desks.Add(db);
            }

            int target = 8, made = 0;
            var rng = new System.Random();
            while (batteries.Count + made < target && desks.Count > 0)
            {
                // the desk farthest from everything already placed
                int best = 0; float bestScore = -1f;
                for (int i = 0; i < desks.Count; i++)
                {
                    float minD = float.MaxValue;
                    foreach (var tk in taken) minD = Mathf.Min(minD, Vector2.Distance(new Vector2(desks[i].center.x, desks[i].center.z), new Vector2(tk.x, tk.z)));
                    float score = minD * (0.8f + 0.4f * (float)rng.NextDouble());
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                Bounds d = desks[best];
                desks.RemoveAt(best);

                var copy = (GameObject)Object.Instantiate(batteries[0].gameObject, batteries[0].transform.parent);
                copy.name = $"Battery {batteries.Count + made + 1}";
                Undo.RegisterCreatedObjectUndo(copy, "Add battery");
                bool alongX = d.size.x >= d.size.z;
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                Vector3 pos = d.center;
                if (alongX) pos.x += side * Mathf.Max(0f, d.extents.x - 0.45f);
                else pos.z += side * Mathf.Max(0f, d.extents.z - 0.45f);
                pos.y = d.max.y + copy.transform.lossyScale.y + 0.02f;
                copy.transform.position = pos;
                taken.Add(pos);
                made++;
            }
            log.Add($"Added {made} batteries ({batteries.Count + made} total)");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("TA / keycard / battery fixes:\n- " + string.Join("\n- ", log));
    }

    private static Renderer FindDeskTop(string stationName)
    {
        GameObject station = GameObject.Find(stationName);
        if (station == null) return null;
        foreach (Renderer r in station.GetComponentsInChildren<Renderer>())
            if (r.name == "TA Desk Top") return r;
        return null;
    }

    [MenuItem("Tools/Escape The Testing Center/TAs Roam The Room + Arms Down + Softer Surge")]
    public static void RoamArmsSound()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        var log = new List<string>();
        var tas = new List<TAController>(Object.FindObjectsByType<TAController>(FindObjectsInactive.Include, FindObjectsSortMode.None));

        // --- roam points spread over the whole room ---
        Camera cam = Camera.main;
        Vector3 spawn = cam != null ? cam.transform.root.position : Vector3.zero;
        const float west = -66f, east = 88f, south = -106f, north = 67f, step = 9f;

        var candidates = new List<Vector3>();
        for (float x = west; x <= east; x += step)
            for (float z = south; z <= north; z += step)
            {
                if (!NavMesh.SamplePosition(new Vector3(x, 1f, z), out NavMeshHit hit, 2.5f, NavMesh.AllAreas)) continue;
                if (Vector2.Distance(new Vector2(hit.position.x, hit.position.z), new Vector2(spawn.x, spawn.z)) < 22f) continue;
                if (tas.Count > 0)
                {
                    var path = new NavMeshPath();
                    NavMesh.SamplePosition(tas[0].transform.position, out NavMeshHit from, 6f, NavMesh.AllAreas);
                    if (!NavMesh.CalculatePath(from.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                }
                candidates.Add(hit.position);
            }

        if (candidates.Count < tas.Count * 4)
        {
            log.Add($"Only {candidates.Count} reachable spots found, roaming not changed");
        }
        else
        {
            var old = GameObject.Find("TA Roam Points");
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject("TA Roam Points");
            Undo.RegisterCreatedObjectUndo(root, "Roam points");

            // pick well spread spots, dealt out to the TAs in turn
            int perTA = 10;
            var chosen = new List<Vector3>();
            var lists = new List<List<Vector3>>();
            foreach (var _ in tas) lists.Add(new List<Vector3>());
            var rng = new System.Random();
            for (int k = 0; k < perTA * tas.Count && candidates.Count > 0; k++)
            {
                int best = 0; float bestScore = -1f;
                for (int i = 0; i < candidates.Count; i++)
                {
                    float minD = 999f;
                    foreach (var c in chosen) minD = Mathf.Min(minD, Vector3.Distance(c, candidates[i]));
                    float score = minD * (0.85f + 0.3f * (float)rng.NextDouble());
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                chosen.Add(candidates[best]);
                lists[k % tas.Count].Add(candidates[best]);
                candidates.RemoveAt(best);
            }

            for (int t = 0; t < tas.Count; t++)
            {
                // walk the points as a loop: always go to the nearest unvisited one
                var pts = lists[t];
                var ordered = new List<Vector3>();
                Vector3 cur = tas[t].transform.position;
                while (pts.Count > 0)
                {
                    int ni = 0;
                    for (int i = 1; i < pts.Count; i++)
                        if (Vector3.Distance(cur, pts[i]) < Vector3.Distance(cur, pts[ni])) ni = i;
                    cur = pts[ni]; ordered.Add(cur); pts.RemoveAt(ni);
                }

                var group = new GameObject($"{tas[t].name} Roam");
                group.transform.SetParent(root.transform);
                var transforms = new Transform[ordered.Count];
                for (int i = 0; i < ordered.Count; i++)
                {
                    var p = new GameObject($"{tas[t].name} Roam Point {i + 1}");
                    p.transform.SetParent(group.transform);
                    p.transform.position = ordered[i];
                    transforms[i] = p.transform;
                }
                Undo.RecordObject(tas[t], "Roam points");
                tas[t].patrolPoints = transforms;
                tas[t].waypointWaitTime = 2f;
                log.Add($"{tas[t].name} now roams {transforms.Length} spots across the room");
            }
        }

        // --- arms down on the TA models ---
        foreach (var ta in tas)
            foreach (Transform child in ta.transform)
                if (child.name.StartsWith("Character_Elf") && child.GetComponent<ArmsDown>() == null)
                    Undo.AddComponent<ArmsDown>(child.gameObject);
        log.Add("TA arms set to rest at their sides");

        // --- softer surge sound on the existing component ---
        var amb = Object.FindAnyObjectByType<OutageAmbience>();
        if (amb != null)
        {
            Undo.RecordObject(amb, "Softer surge");
            amb.surgeSwell = 1.3f;
            amb.footstepVolume = 0.35f;
            log.Add("Surge sound softened");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Roam / arms / sound:\n- " + string.Join("\n- ", log));
    }

    [MenuItem("Tools/Escape The Testing Center/Longer TA Detection Range")]
    public static void LongerDetection()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var ta in Object.FindObjectsByType<TAController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(ta, "TA detection");
            ta.detectionRadius = 18f;   // was 8, too short for the scaled-up room
            ta.fieldOfView = 120f;      // a bit wider than 110
            ta.catchDistance = 3.5f;    // only caught when it's right on you (big TA + big player)
        }
        var fx = Object.FindAnyObjectByType<TAProximityEffects>();
        if (fx != null)
        {
            Undo.RecordObject(fx, "TA proximity range");
            fx.startDistance = 17f; // heartbeat + vignette start a bit further away (was 14)
            fx.fullDistance = 5f;   // full strength a bit sooner (was 3)
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("TAs see up to 18 m and chase, catch only within 3.5 m; heartbeat/vignette start at 17 m.");
    }
}
