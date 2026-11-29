using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Tools > Escape The Testing Center > Set Up Power Outage
/// Adds the outage controller, 4 emergency lights around the room, an on-screen
/// warning message and dust particles to the open scene. Run it once, then move
/// the lights wherever you like.
/// </summary>
public static class PowerOutageSetup
{
    private const string MaterialFolder = "Assets/Materials";
    private const string BulbMaterialPath = MaterialFolder + "/EmergencyBulb.mat";
    private const string UrpParticleMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

    [MenuItem("Tools/Escape The Testing Center/Set Up Power Outage")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        if (Object.FindAnyObjectByType<PowerOutageController>() != null)
        {
            EditorUtility.DisplayDialog("Power Outage", "This scene already has a PowerOutageController.", "OK");
            return;
        }

        // ----- figure out where the room is -----
        Bounds furniture = new Bounds();
        bool hasFurniture = false;
        float floorY = float.MaxValue;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer) continue;
            string n = r.gameObject.name.ToLower();
            bool isFloor = n.Contains("plane") || n.Contains("ground") || n.Contains("floor");
            bool isPlayer = n.Contains("player") || n.Contains("capsule");
            if (isFloor) { floorY = Mathf.Min(floorY, r.bounds.max.y); continue; }
            if (isPlayer) continue;
            if (!hasFurniture) { furniture = r.bounds; hasFurniture = true; }
            else furniture.Encapsulate(r.bounds);
        }
        if (!hasFurniture) furniture = new Bounds(Vector3.zero, new Vector3(10f, 2f, 10f));
        if (floorY == float.MaxValue) floorY = furniture.min.y;
        float lightY = floorY + 3f;
        Vector3 c = furniture.center;
        Vector3 e = furniture.extents + new Vector3(1f, 0f, 1f);

        // ----- controller -----
        var root = new GameObject("Power Outage System");
        Undo.RegisterCreatedObjectUndo(root, "Set Up Power Outage");
        var controller = root.AddComponent<PowerOutageController>();

        // ----- emergency lights -----
        var lightsParent = new GameObject("Emergency Lights");
        lightsParent.transform.SetParent(root.transform);
        Material bulbMat = GetOrCreateBulbMaterial();

        Vector3[] spots =
        {
            new Vector3(c.x - e.x, lightY, c.z - e.z),
            new Vector3(c.x + e.x, lightY, c.z - e.z),
            new Vector3(c.x - e.x, lightY, c.z + e.z),
            new Vector3(c.x + e.x, lightY, c.z + e.z),
        };
        EmergencyLight.Mode[] modes =
        {
            EmergencyLight.Mode.Pulse, EmergencyLight.Mode.Rotate,
            EmergencyLight.Mode.Pulse, EmergencyLight.Mode.Flicker,
        };

        for (int i = 0; i < spots.Length; i++)
        {
            var go = new GameObject($"Emergency Light {i + 1} ({modes[i]})");
            go.transform.SetParent(lightsParent.transform);
            go.transform.position = spots[i];

            var light = go.AddComponent<Light>();
            if (modes[i] == EmergencyLight.Mode.Rotate)
            {
                light.type = LightType.Spot;
                light.spotAngle = 70f;
                go.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            }
            else
            {
                light.type = LightType.Point;
            }
            light.shadows = LightShadows.Soft;
            light.color = new Color(1f, 0.08f, 0.04f);

            var em = go.AddComponent<EmergencyLight>();
            em.mode = modes[i];
            if (modes[i] == EmergencyLight.Mode.Rotate) { em.intensity = 15f; em.range = 18f; }

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Bulb";
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(go.transform, false);
            bulb.transform.localScale = Vector3.one * 0.15f;
            var br = bulb.GetComponent<MeshRenderer>();
            br.sharedMaterial = bulbMat;
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            em.bulbRenderer = br;

            controller.emergencyLights.Add(em);
        }

        // ----- warning message on the existing HUD -----
        var interaction = Object.FindAnyObjectByType<PlayerInteraction>();
        Canvas canvas = null;
        if (interaction != null && interaction.objectiveText != null) canvas = interaction.objectiveText.canvas;
        if (canvas == null) canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            var msgGo = new GameObject("Outage Message", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(msgGo, "Set Up Power Outage");
            msgGo.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)msgGo.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -80f);
            rt.sizeDelta = new Vector2(900f, 140f);
            var tmp = msgGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 42;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(1f, 0.2f, 0.15f);
            tmp.text = controller.outageMessage;
            tmp.raycastTarget = false;
            controller.messageText = tmp;
        }

        // ----- dust on the camera -----
        Camera cam = Camera.main;
        if (cam != null && cam.GetComponent<DustMotes>() == null)
        {
            var dust = Undo.AddComponent<DustMotes>(cam.gameObject);
            dust.particleMaterial = AssetDatabase.LoadAssetAtPath<Material>(UrpParticleMaterial);
        }

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Power outage set up. Move the Emergency Lights where you want them, then press Play. Press O in Play mode to toggle the outage.");
    }

    [MenuItem("Tools/Escape The Testing Center/Add Horror Ground Fog")]
    public static void AddGroundFog()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        Camera cam = Camera.main;
        if (cam == null)
        {
            EditorUtility.DisplayDialog("Ground Fog", "No camera tagged MainCamera found in this scene.", "OK");
            return;
        }
        var fog = cam.GetComponent<GroundFog>();
        if (fog == null) fog = Undo.AddComponent<GroundFog>(cam.gameObject);
        fog.particleMaterial = AssetDatabase.LoadAssetAtPath<Material>(UrpParticleMaterial);
        Selection.activeGameObject = cam.gameObject;
        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
        Debug.Log("Ground fog added to the Main Camera. It fades in when the power goes out.");
    }

    [MenuItem("Tools/Escape The Testing Center/Add Flashlight, TA Scares and Breaker Puzzle")]
    public static void AddGameplayEffects()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", "Stop Play mode first, then run this again.", "OK");
            return;
        }

        Camera cam = Camera.main;
        var outage = Object.FindAnyObjectByType<PowerOutageController>();
        if (cam == null || outage == null)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center",
                "Needs a Main Camera and the Power Outage System. Run 'Set Up Power Outage' first.", "OK");
            return;
        }

        // 1) flashlight on the camera
        if (cam.GetComponent<Flashlight>() == null) Undo.AddComponent<Flashlight>(cam.gameObject);

        // 2) TA proximity effects on the outage system
        if (outage.GetComponent<TAProximityEffects>() == null) Undo.AddComponent<TAProximityEffects>(outage.gameObject);

        // 3) breaker puzzle + batteries, placed around the player (move them where you want)
        if (Object.FindAnyObjectByType<BreakerBox>() == null)
        {
            Transform playerT = cam.transform.root;
            Vector3 p = playerT.position;
            var root = new GameObject("Puzzle And Pickups");
            Undo.RegisterCreatedObjectUndo(root, "Add gameplay effects");

            Material grey = GetOrCreateLit("BreakerBox", new Color(0.25f, 0.27f, 0.3f));
            Material amber = GetOrCreateLit("Fuse", new Color(1f, 0.6f, 0.1f));
            Material green = GetOrCreateLit("Battery", new Color(0.2f, 0.8f, 0.3f));
            Material lampMat = GetOrCreateBulbMaterial();

            // breaker box
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Breaker Box";
            box.transform.SetParent(root.transform);
            box.transform.position = Floor(p + new Vector3(-6f, 0f, 4f), playerT) + Vector3.up * 1.4f;
            box.transform.localScale = new Vector3(0.7f, 1f, 0.3f);
            box.GetComponent<Renderer>().sharedMaterial = grey;
            var breaker = box.AddComponent<BreakerBox>();
            breaker.power = outage;
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = "Status Lamp";
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            lamp.transform.SetParent(box.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 0.35f, -0.55f);
            lamp.transform.localScale = new Vector3(0.12f, 0.08f, 0.2f);
            lamp.GetComponent<Renderer>().sharedMaterial = lampMat;
            breaker.statusLamp = lamp.GetComponent<Renderer>();

            // fuse
            var fuse = MakePickup("Fuse", PrimitiveType.Cylinder, new Vector3(0.12f, 0.15f, 0.12f), amber, root.transform,
                Floor(p + new Vector3(8f, 0f, 6f), playerT) + Vector3.up * 0.3f);
            fuse.AddComponent<FusePickup>();

            // batteries
            Vector3[] spots = { new Vector3(4f, 0f, -4f), new Vector3(-8f, 0f, -6f), new Vector3(10f, 0f, -2f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var b = MakePickup($"Battery {i + 1}", PrimitiveType.Cylinder, new Vector3(0.1f, 0.14f, 0.1f), green, root.transform,
                    Floor(p + spots[i], playerT) + Vector3.up * 0.3f);
                b.AddComponent<BatteryPickup>();
            }
        }

        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
        Debug.Log("Added flashlight (F), TA proximity effects and the breaker puzzle. Move 'Puzzle And Pickups' objects to good spots on the map.");
    }

    [MenuItem("Tools/Escape The Testing Center/Hide Pickups Around The Desks")]
    public static void ScatterPickups()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", "Stop Play mode first, then run this again.", "OK");
            return;
        }

        Camera cam = Camera.main;
        Vector3 spawn = cam != null ? cam.transform.root.position : Vector3.zero;
        Transform player = cam != null ? cam.transform.root : null;

        // desk tops: individual desk/table meshes
        var spots = new System.Collections.Generic.List<Vector3>();
        var deskBounds = new System.Collections.Generic.Dictionary<Vector3, Bounds>();
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            string n = r.gameObject.name.ToLower();
            if (!(n.StartsWith("td") || n.Contains("desk") || n.Contains("table"))) continue;
            Bounds b = r.bounds;
            if (b.size.x > 12f || b.size.z > 12f || b.size.y > 3f) continue; // skip whole rows/groups
            if (Vector3.Distance(Flat(b.center), Flat(spawn)) < 12f) continue; // not right at spawn
            Vector3 top = new Vector3(b.center.x, b.max.y, b.center.z); // top of the desk
            spots.Add(top);
            deskBounds[top] = b;
        }

        if (spots.Count < 5)
        {
            EditorUtility.DisplayDialog("Escape The Testing Center", $"Only found {spots.Count} desks. Place the pickups by hand.", "OK");
            return;
        }

        var items = new System.Collections.Generic.List<Transform>();
        var fuse = Object.FindAnyObjectByType<FusePickup>();
        var breaker = Object.FindAnyObjectByType<BreakerBox>();
        if (fuse != null) items.Add(fuse.transform);
        if (breaker != null) items.Add(breaker.transform);
        foreach (var b in Object.FindObjectsByType<BatteryPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) items.Add(b.transform);

        // spread them out: each item goes to the desk farthest from everything already placed
        var used = new System.Collections.Generic.List<Vector3> { spawn };
        var rng = new System.Random();
        foreach (Transform item in items)
        {
            Vector3 bestSpot = spots[0];
            float bestScore = -1f;
            foreach (Vector3 s in spots)
            {
                float minD = float.MaxValue;
                foreach (Vector3 u in used) minD = Mathf.Min(minD, Vector3.Distance(Flat(s), Flat(u)));
                float score = minD * (0.75f + 0.5f * (float)rng.NextDouble()); // a bit of randomness
                if (score > bestScore) { bestScore = score; bestSpot = s; }
            }
            used.Add(bestSpot);

            Undo.RecordObject(item, "Hide pickups");
            bool isBreaker = item.GetComponent<BreakerBox>() != null;
            if (!isBreaker) item.localScale = new Vector3(0.3f, 0.4f, 0.3f); // big enough to spot and aim at

            if (deskBounds.TryGetValue(bestSpot, out Bounds db))
                item.position = isBreaker ? DeskEnd(db, rng) : DeskTopEnd(db, item, player, rng);
            else
                item.position = DeskTop(bestSpot, item, player, rng);
            spots.Remove(bestSpot);
        }

        EditorSceneManager.MarkSceneDirty(items.Count > 0 ? items[0].gameObject.scene : UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"Hid {items.Count} pickups on desks around the map. Run it again for a new layout.");
    }

    // a free spot on top of a desk (tries a few points so it doesn't land inside a monitor)
    private static Vector3 DeskTop(Vector3 deskCenter, Transform item, Transform player, System.Random rng)
    {
        float height = item.GetComponent<BreakerBox>() != null ? 0.5f : 0.15f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 probe = deskCenter + new Vector3((float)(rng.NextDouble() - 0.5) * 1.2f, 0f, (float)(rng.NextDouble() - 0.5) * 0.6f);
            var hits = Physics.RaycastAll(probe + Vector3.up * 10f, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(item)) continue;
                if (player != null && h.collider.transform.IsChildOf(player)) continue;
                string n = h.collider.gameObject.name.ToLower();
                bool isDesk = n.StartsWith("td") || n.Contains("desk") || n.Contains("table");
                if (isDesk) return h.point + Vector3.up * height;
                break; // hit a monitor/keyboard first: try another point
            }
        }
        // no colliders on the desk: use its bounding box top
        return deskCenter + Vector3.up * height;
    }

    // lying on the desk near one end: the open part, away from monitors and keyboards
    private static Vector3 DeskTopEnd(Bounds b, Transform item, Transform player, System.Random rng)
    {
        bool alongX = b.size.x >= b.size.z;
        float side = rng.NextDouble() < 0.5 ? -1f : 1f;
        Vector3 p = b.center;
        float inset = 0.45f;
        if (alongX) p.x += side * Mathf.Max(0f, b.extents.x - inset);
        else p.z += side * Mathf.Max(0f, b.extents.z - inset);

        float top = b.max.y;
        var hits = Physics.RaycastAll(new Vector3(p.x, b.max.y + 5f, p.z), Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, c) => a.distance.CompareTo(c.distance));
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(item)) continue;
            if (player != null && h.collider.transform.IsChildOf(player)) continue;
            top = h.point.y;
            break;
        }
        p.y = top + item.lossyScale.y + 0.02f; // cylinder half-height is its Y scale
        return p;
    }

    // standing on the floor at the very end of a desk, facing along it
    private static Vector3 DeskEnd(Bounds b, System.Random rng)
    {
        bool alongX = b.size.x >= b.size.z;
        float side = rng.NextDouble() < 0.5 ? -1f : 1f;
        Vector3 end = b.center;
        if (alongX) end.x += side * (b.extents.x + 0.25f);
        else end.z += side * (b.extents.z + 0.25f);
        end.y = b.max.y + 0.1f; // box centre just above desk height, easy to reach
        return end;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private static GameObject MakePickup(string name, PrimitiveType shape, Vector3 scale, Material mat, Transform parent, Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        // bigger, easy-to-aim-at collider
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(4f, 3f, 4f);
        col.isTrigger = true; // you can walk through it but still look at it
        return go;
    }

    // finds the floor under a point (ignoring the player)
    private static Vector3 Floor(Vector3 near, Transform player)
    {
        var hits = Physics.RaycastAll(near + Vector3.up * 30f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
            if (!h.collider.transform.IsChildOf(player)) return h.point;
        return new Vector3(near.x, 1f, near.z);
    }

    private static Material GetOrCreateLit(string name, Color color)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets", "Materials");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(shader != null ? shader : Shader.Find("Standard"));
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Material GetOrCreateBulbMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(BulbMaterialPath);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets", "Materials");
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        var mat = new Material(shader != null ? shader : Shader.Find("Unlit/Color"));
        mat.name = "EmergencyBulb";
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0.08f, 0.04f));
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(1f, 0.08f, 0.04f));
        AssetDatabase.CreateAsset(mat, BulbMaterialPath);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
