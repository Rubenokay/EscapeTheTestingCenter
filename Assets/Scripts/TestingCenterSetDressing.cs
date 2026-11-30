using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[ExecuteAlways]
public class TestingCenterSetDressing : MonoBehaviour
{
    private static readonly string[] LegacyExitDoorPartNames =
    {
        "Door Inset Panel",
        "Vision Window",
        "Window Frame Top",
        "Window Frame Bottom",
        "Window Frame Left",
        "Window Frame Right",
        "Push Bar",
        "Push Bar Bracket Left",
        "Push Bar Bracket Right",
        "Door Handle",
        "Door Hinge Upper",
        "Door Hinge Middle",
        "Door Hinge Lower"
    };

    public Transform exitDoor;
    public Transform exitSign;
    public Material cameraFlashMaterial;

    private TMP_FontAsset signFont;
    private Transform generatedRoot;

    private void Start()
    {
        BuildSetDressing();
    }

#if UNITY_EDITOR
    private void OnEnable()
    {
        if (!Application.isPlaying)
            EditorApplication.delayCall += BuildSetDressingInEditor;
    }

    private void OnDisable()
    {
        EditorApplication.delayCall -= BuildSetDressingInEditor;
    }

    private void BuildSetDressingInEditor()
    {
        if (this == null || Application.isPlaying ||
            EditorApplication.isPlayingOrWillChangePlaymode || !gameObject.scene.IsValid())
            return;

        BuildSetDressing();
    }
#endif

    private bool BuildSetDressing()
    {
        generatedRoot = transform.Find("Generated Set Dressing");
        if (generatedRoot != null)
        {
            if (generatedRoot.GetComponentInChildren<GeneratedPartAppearance>(true) != null)
                return false;

            DestroySceneObject(generatedRoot.gameObject);
        }

        RemoveLegacyGeneratedChildren(exitSign, "Exit Sign Backplate");
        if (exitDoor != null)
        {
            foreach (string partName in LegacyExitDoorPartNames)
                RemoveLegacyGeneratedChildren(exitDoor, partName);
        }

        var generatedRootObject = new GameObject("Generated Set Dressing");
        generatedRoot = generatedRootObject.transform;
        generatedRoot.SetParent(transform, false);

        signFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        if (exitSign == null)
            Debug.LogError("Testing center set dressing requires the exit sign.", this);
        else
            AddExitSignBacking();

        if (exitDoor == null)
            Debug.LogError("Testing center set dressing requires the exit door.", this);
        else
            BuildExitDoor();

        BuildCampusSign();
        BuildSecurityCameras();
        BuildTeachingAssistantStations();
        BuildPlanters();
        BuildKeycardReader();

        if (signFont == null)
            Debug.LogError("Testing center signs could not load the LiberationSans SDF font.", this);
        if (cameraFlashMaterial == null)
            Debug.LogError("Testing center ceiling cameras require the monitor flash material.", this);

#if UNITY_EDITOR
        if (!Application.isPlaying && gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        return true;
    }

    private void RemoveLegacyGeneratedChildren(Transform parent, string childName)
    {
        if (parent == null)
            return;

        Transform child = parent.Find(childName);
        if (child != null)
            DestroySceneObject(child.gameObject);
    }

    private void DestroySceneObject(GameObject target)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            DestroyImmediate(target);
            return;
        }
#endif
        Destroy(target);
    }

    private void AddExitSignBacking()
    {
        CreatePart(
            "Exit Sign Backplate",
            PrimitiveType.Cube,
            exitSign,
            new Vector3(0f, 0f, -0.17f),
            Quaternion.identity,
            new Vector3(1.18f, 1.32f, 1f),
            new Color(0.055f, 0.075f, 0.095f),
            0.45f,
            0.32f);
    }

    private void BuildExitDoor()
    {
        Renderer doorRenderer = exitDoor.GetComponent<Renderer>();
        if (doorRenderer == null)
        {
            Debug.LogError("Exit door requires a renderer for its door model.", exitDoor);
            return;
        }

        SetColor(doorRenderer, new Color(0.18f, 0.24f, 0.29f), 0.55f, 0.38f);

        CreateDoorPart("Door Inset Panel", new Vector3(0f, 0f, -0.505f),
            new Vector3(0.88f, 0.9f, 0.04f), new Color(0.23f, 0.3f, 0.35f), 0.4f, 0.3f);

        CreateDoorPart("Vision Window", new Vector3(0f, 0.27f, -0.518f),
            new Vector3(0.24f, 0.28f, 0.035f), new Color(0.055f, 0.16f, 0.2f), 0.2f, 0.65f);

        Color frameColor = new Color(0.62f, 0.67f, 0.69f);
        CreateDoorPart("Window Frame Top", new Vector3(0f, 0.425f, -0.53f),
            new Vector3(0.31f, 0.025f, 0.05f), frameColor, 0.7f, 0.48f);
        CreateDoorPart("Window Frame Bottom", new Vector3(0f, 0.115f, -0.53f),
            new Vector3(0.31f, 0.025f, 0.05f), frameColor, 0.7f, 0.48f);
        CreateDoorPart("Window Frame Left", new Vector3(-0.15f, 0.27f, -0.53f),
            new Vector3(0.025f, 0.32f, 0.05f), frameColor, 0.7f, 0.48f);
        CreateDoorPart("Window Frame Right", new Vector3(0.15f, 0.27f, -0.53f),
            new Vector3(0.025f, 0.32f, 0.05f), frameColor, 0.7f, 0.48f);

        CreateDoorPart("Push Bar", new Vector3(0f, -0.17f, -0.535f),
            new Vector3(0.48f, 0.025f, 0.05f), frameColor, 0.72f, 0.55f);
        CreateDoorPart("Push Bar Bracket Left", new Vector3(-0.22f, -0.17f, -0.53f),
            new Vector3(0.035f, 0.07f, 0.06f), frameColor, 0.72f, 0.55f);
        CreateDoorPart("Push Bar Bracket Right", new Vector3(0.22f, -0.17f, -0.53f),
            new Vector3(0.035f, 0.07f, 0.06f), frameColor, 0.72f, 0.55f);

        CreateDoorPart("Door Handle", new Vector3(0.39f, -0.17f, -0.54f),
            new Vector3(0.055f, 0.13f, 0.045f), new Color(0.76f, 0.55f, 0.2f), 0.75f, 0.5f);
        CreateDoorPart("Door Hinge Upper", new Vector3(-0.48f, 0.34f, -0.47f),
            new Vector3(0.035f, 0.12f, 0.1f), frameColor, 0.7f, 0.45f);
        CreateDoorPart("Door Hinge Middle", new Vector3(-0.48f, 0f, -0.47f),
            new Vector3(0.035f, 0.12f, 0.1f), frameColor, 0.7f, 0.45f);
        CreateDoorPart("Door Hinge Lower", new Vector3(-0.48f, -0.34f, -0.47f),
            new Vector3(0.035f, 0.12f, 0.1f), frameColor, 0.7f, 0.45f);

        CreatePart("Exit Door Frame Left", PrimitiveType.Cube, generatedRoot,
            new Vector3(90.95f, 2.65f, -41.55f), Quaternion.identity,
            new Vector3(0.1f, 3.75f, 0.1f), frameColor, 0.6f, 0.4f);
        CreatePart("Exit Door Frame Right", PrimitiveType.Cube, generatedRoot,
            new Vector3(90.95f, 2.65f, -38.45f), Quaternion.identity,
            new Vector3(0.1f, 3.75f, 0.1f), frameColor, 0.6f, 0.4f);
        CreatePart("Exit Door Frame Header", PrimitiveType.Cube, generatedRoot,
            new Vector3(90.95f, 4.52f, -40f), Quaternion.identity,
            new Vector3(0.1f, 0.12f, 3.1f), frameColor, 0.6f, 0.4f);
    }

    private void CreateDoorPart(string name, Vector3 localPosition, Vector3 localScale, Color color,
        float metallic, float smoothness)
    {
        CreatePart(name, PrimitiveType.Cube, exitDoor, localPosition, Quaternion.identity,
            localScale, color, metallic, smoothness);
    }

    private void BuildCampusSign()
    {
        var sign = new GameObject("UTD Testing Center Sign");
        sign.transform.SetParent(generatedRoot, false);
        sign.transform.localPosition = new Vector3(11f, 8.3f, 69.9f);

        Color orange = new Color(0.92f, 0.35f, 0.06f);
        Color green = new Color(0.03f, 0.48f, 0.24f);
        CreatePart("Campus Sign Panel", PrimitiveType.Cube, sign.transform, Vector3.zero,
            Quaternion.identity, new Vector3(4.5f, 1.65f, 0.12f),
            new Color(0.055f, 0.085f, 0.13f), 0.15f, 0.28f);
        CreatePart("UTD Orange Stripe", PrimitiveType.Cube, sign.transform,
            new Vector3(0f, 0.72f, -0.075f), Quaternion.identity,
            new Vector3(4.2f, 0.045f, 0.035f), orange, 0f, 0.18f);
        CreatePart("UTD Green Stripe", PrimitiveType.Cube, sign.transform,
            new Vector3(0f, -0.72f, -0.075f), Quaternion.identity,
            new Vector3(4.2f, 0.045f, 0.035f), green, 0f, 0.18f);

        CreateLabel("UTD Sign Heading", "UTD", sign.transform,
            new Vector3(0f, 0.39f, -0.071f), 30f, orange);
        CreateLabel("UTD Sign Subheading", "TESTING CENTER", sign.transform,
            new Vector3(0f, -0.4f, -0.071f), 16f, green);
    }

    private void BuildSecurityCameras()
    {
        CreateCamera("Security Camera NW", new Vector3(-67f, 10.3f, 68f), new Vector3(-15f, 1f, -10f), false);
        CreateCamera("Security Camera NE", new Vector3(89f, 10.3f, 68f), new Vector3(48f, 1f, -10f), false);
        CreateCamera("Security Camera SW", new Vector3(-67f, 10.3f, -108f), new Vector3(-15f, 1f, -48f), false);
        CreateCamera("Security Camera SE", new Vector3(89f, 10.3f, -108f), new Vector3(48f, 1f, -48f), false);

        float[] cameraXPositions = { -45f, 10f, 65f };
        float[] cameraZPositions = { 45f, 0f, -45f, -90f };
        int cameraNumber = 1;
        foreach (float z in cameraZPositions)
        {
            foreach (float x in cameraXPositions)
            {
                Vector3 position = new Vector3(x, 12.76f, z);
                CreateCamera(
                    "Ceiling Security Camera " + cameraNumber.ToString("00"),
                    position,
                    new Vector3(11f, 1f, -20f),
                    true);
                cameraNumber++;
            }
        }
    }

    private void CreateCamera(string name, Vector3 position, Vector3 target, bool flickerStatusLight)
    {
        var cameraRoot = new GameObject(name);
        cameraRoot.transform.SetParent(generatedRoot, false);
        cameraRoot.transform.position = position;
        cameraRoot.transform.rotation = Quaternion.LookRotation(target - position, Vector3.up);

        CreatePart("Camera Wall Mount", PrimitiveType.Cube, cameraRoot.transform,
            new Vector3(0f, 0f, -0.19f), Quaternion.identity,
            new Vector3(0.42f, 0.28f, 0.06f), new Color(0.18f, 0.21f, 0.23f), 0.55f, 0.4f);
        CreatePart("Camera Housing", PrimitiveType.Cube, cameraRoot.transform, Vector3.zero,
            Quaternion.identity, new Vector3(0.34f, 0.2f, 0.28f),
            new Color(0.72f, 0.74f, 0.71f), 0.18f, 0.3f);
        CreatePart("Camera Lens Hood", PrimitiveType.Cylinder, cameraRoot.transform,
            new Vector3(0f, 0f, 0.16f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.11f, 0.075f, 0.11f), new Color(0.24f, 0.27f, 0.29f), 0.5f, 0.5f);
        CreatePart("Camera Lens", PrimitiveType.Sphere, cameraRoot.transform,
            new Vector3(0f, 0f, 0.24f), Quaternion.identity,
            new Vector3(0.11f, 0.11f, 0.045f), new Color(0.025f, 0.04f, 0.05f), 0.35f, 0.75f);
        GameObject statusLed = CreatePart("Camera Status LED", PrimitiveType.Sphere, cameraRoot.transform,
            new Vector3(0.12f, 0.065f, 0.12f), Quaternion.identity,
            Vector3.one * (flickerStatusLight ? 0.07f : 0.035f),
            flickerStatusLight ? Color.white : new Color(0.85f, 0.035f, 0.02f), 0f, 0.2f);

        if (flickerStatusLight)
        {
            MeshRenderer renderer = statusLed.GetComponent<MeshRenderer>();
            if (cameraFlashMaterial != null)
                renderer.sharedMaterial = cameraFlashMaterial;

            Light flashLight = statusLed.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = Color.white;
            flashLight.intensity = 0.8f;
            flashLight.range = 3f;
            flashLight.shadows = LightShadows.None;

            statusLed.AddComponent<MonitorFlicker>().Configure(renderer, flashLight);
        }
    }

    private void BuildTeachingAssistantStations()
    {
        CreateTeachingAssistantStation(
            "North Teaching Assistant Station",
            new Vector3(20f, 1f, 67.8f),
            0f,
            2f);
        CreateTeachingAssistantStation(
            "Exit Teaching Assistant Station",
            new Vector3(89.4f, 1f, -48.5f),
            90f,
            1.45f);
    }

    private void CreateTeachingAssistantStation(string name, Vector3 position, float facing, float bannerOffset)
    {
        var station = new GameObject(name);
        station.transform.SetParent(generatedRoot, false);
        station.transform.position = position;
        station.transform.rotation = Quaternion.Euler(0f, facing, 0f);

        Color deskColor = new Color(0.36f, 0.24f, 0.16f);
        Color trimColor = new Color(0.18f, 0.22f, 0.24f);
        CreatePart("TA Desk Top", PrimitiveType.Cube, station.transform,
            new Vector3(0f, 0.9f, 0f), Quaternion.identity,
            new Vector3(3.45f, 0.16f, 1.65f), deskColor, 0.08f, 0.25f);

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                CreatePart("TA Desk Leg", PrimitiveType.Cube, station.transform,
                    new Vector3(x * 1.52f, 0.43f, z * 0.7f), Quaternion.identity,
                    new Vector3(0.15f, 0.86f, 0.15f), trimColor, 0.28f, 0.35f);
            }
        }

        var computer = new GameObject("TA Computer");
        computer.transform.SetParent(station.transform, false);
        CreatePart("Monitor Stand", PrimitiveType.Cube, computer.transform,
            new Vector3(0f, 1.19f, 0f), Quaternion.identity,
            new Vector3(0.22f, 0.4f, 0.18f), trimColor, 0.45f, 0.48f);
        CreatePart("Monitor Foot", PrimitiveType.Cube, computer.transform,
            new Vector3(0f, 1f, 0f), Quaternion.identity,
            new Vector3(0.9f, 0.06f, 0.48f), trimColor, 0.4f, 0.45f);
        CreatePart("Monitor Casing", PrimitiveType.Cube, computer.transform,
            new Vector3(0f, 1.75f, 0f), Quaternion.identity,
            new Vector3(2f, 1.16f, 0.13f), trimColor, 0.35f, 0.42f);
        CreatePart("Monitor Screen", PrimitiveType.Cube, computer.transform,
            new Vector3(0f, 1.75f, -0.075f), Quaternion.identity,
            new Vector3(1.75f, 0.9f, 0.02f), new Color(0.13f, 0.2f, 0.24f), 0.05f, 0.3f);
        CreatePart("TA Keyboard", PrimitiveType.Cube, station.transform,
            new Vector3(0f, 1f, -0.52f), Quaternion.identity,
            new Vector3(1.2f, 0.05f, 0.36f), trimColor, 0.25f, 0.38f);
        CreatePart("TA Mouse", PrimitiveType.Sphere, station.transform,
            new Vector3(0.67f, 1.02f, -0.52f), Quaternion.identity,
            new Vector3(0.16f, 0.06f, 0.22f), trimColor, 0.25f, 0.4f);

        CreateDeskPlant(station.transform);
        BuildTeachingAssistantBanner(station.transform, bannerOffset);
    }

    private void CreateDeskPlant(Transform station)
    {
        Color leafGreen = new Color(0.12f, 0.42f, 0.18f);
        CreatePart("TA Desk Plant Pot", PrimitiveType.Cylinder, station,
            new Vector3(-1.32f, 1.08f, 0.18f), Quaternion.identity,
            new Vector3(0.3f, 0.14f, 0.3f), new Color(0.7f, 0.29f, 0.12f), 0.05f, 0.2f);
        CreatePart("TA Desk Plant Soil", PrimitiveType.Cylinder, station,
            new Vector3(-1.32f, 1.21f, 0.18f), Quaternion.identity,
            new Vector3(0.24f, 0.025f, 0.24f), new Color(0.12f, 0.08f, 0.05f), 0f, 0.1f);

        for (int i = 0; i < 5; i++)
        {
            float angle = i * (Mathf.PI * 2f / 5f);
            Vector3 leafPosition = new Vector3(
                -1.32f + Mathf.Cos(angle) * 0.08f,
                1.45f + (i % 2) * 0.045f,
                0.18f + Mathf.Sin(angle) * 0.08f);
            Quaternion leafRotation = Quaternion.FromToRotation(
                Vector3.up,
                new Vector3(Mathf.Cos(angle), 0.55f, Mathf.Sin(angle)).normalized);
            CreatePart("TA Desk Plant Leaf", PrimitiveType.Capsule, station,
                leafPosition, leafRotation, new Vector3(0.06f, 0.26f, 0.06f),
                leafGreen, 0f, 0.15f);
        }
    }

    private void BuildTeachingAssistantBanner(Transform station, float wallOffset)
    {
        var banner = new GameObject("Teaching Assistant Banner");
        banner.transform.SetParent(station, false);
        banner.transform.localPosition = new Vector3(0f, 3.55f, wallOffset);

        CreatePart("TA Banner Panel", PrimitiveType.Cube, banner.transform, Vector3.zero,
            Quaternion.identity, new Vector3(2.7f, 0.78f, 0.08f),
            new Color(0.055f, 0.085f, 0.13f), 0.12f, 0.25f);
        CreatePart("TA Banner Orange Stripe", PrimitiveType.Cube, banner.transform,
            new Vector3(0f, 0.3f, -0.055f), Quaternion.identity,
            new Vector3(2.5f, 0.045f, 0.025f), new Color(0.92f, 0.35f, 0.06f), 0f, 0.18f);
        CreateLabel("Teaching Assistant Banner Text", "Teaching assistant", banner.transform,
            new Vector3(0f, -0.02f, -0.047f), 14f, Color.white);
    }

    private void BuildPlanters()
    {
        CreatePlanter("Northwest Planter", new Vector3(-62f, 1f, 61f));
        CreatePlanter("Northeast Planter", new Vector3(83f, 1f, 61f));
        CreatePlanter("Southwest Planter", new Vector3(-62f, 1f, -102f));
        CreatePlanter("Southeast Planter", new Vector3(83f, 1f, -102f));
    }

    private void CreatePlanter(string name, Vector3 position)
    {
        var planter = new GameObject(name);
        planter.transform.SetParent(generatedRoot, false);
        planter.transform.position = position;

        CreatePart("Planter Pot", PrimitiveType.Cylinder, planter.transform,
            new Vector3(0f, 0.3f, 0f), Quaternion.identity,
            new Vector3(0.42f, 0.3f, 0.42f), new Color(0.23f, 0.18f, 0.15f), 0.05f, 0.22f);
        CreatePart("Planter Soil", PrimitiveType.Cylinder, planter.transform,
            new Vector3(0f, 0.57f, 0f), Quaternion.identity,
            new Vector3(0.35f, 0.035f, 0.35f), new Color(0.12f, 0.09f, 0.06f), 0f, 0.1f);
        CreatePart("Plant Stem", PrimitiveType.Cylinder, planter.transform,
            new Vector3(0f, 0.98f, 0f), Quaternion.identity,
            new Vector3(0.045f, 0.42f, 0.045f), new Color(0.12f, 0.25f, 0.1f), 0f, 0.15f);

        for (int i = 0; i < 7; i++)
        {
            float angle = i * (Mathf.PI * 2f / 7f);
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0.65f, Mathf.Sin(angle)).normalized;
            Vector3 leafPosition = new Vector3(Mathf.Cos(angle) * 0.12f, 1.02f, Mathf.Sin(angle) * 0.12f);
            Quaternion leafRotation = Quaternion.FromToRotation(Vector3.up, outward);
            Color leafColor = i % 2 == 0
                ? new Color(0.1f, 0.39f, 0.16f)
                : new Color(0.16f, 0.48f, 0.2f);
            CreatePart("Plant Leaf", PrimitiveType.Capsule, planter.transform,
                leafPosition, leafRotation, new Vector3(0.075f, 0.48f, 0.075f),
                leafColor, 0f, 0.18f);
        }
    }

    private void BuildKeycardReader()
    {
        CreatePart("Exit Keycard Reader", PrimitiveType.Cube, generatedRoot,
            new Vector3(90.88f, 2.15f, -42.08f), Quaternion.identity,
            new Vector3(0.08f, 0.28f, 0.16f), new Color(0.07f, 0.1f, 0.13f), 0.35f, 0.35f);
        CreatePart("Reader Card Slot", PrimitiveType.Cube, generatedRoot,
            new Vector3(90.83f, 2.14f, -42.08f), Quaternion.identity,
            new Vector3(0.025f, 0.025f, 0.1f), new Color(0.92f, 0.35f, 0.06f), 0f, 0.2f);
        CreatePart("Reader Status Light", PrimitiveType.Sphere, generatedRoot,
            new Vector3(90.82f, 2.24f, -42.08f), Quaternion.identity,
            Vector3.one * 0.035f, new Color(0.08f, 0.55f, 0.22f), 0f, 0.18f);
    }

    private void CreateLabel(string name, string text, Transform parent, Vector3 localPosition,
        float fontSize, Color color)
    {
        var labelObject = new GameObject(name, typeof(TextMeshPro));
        labelObject.transform.SetParent(parent, false);
        labelObject.transform.localPosition = localPosition;

        TextMeshPro label = labelObject.GetComponent<TextMeshPro>();
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = color;
        if (signFont != null) label.font = signFont;
        label.ForceMeshUpdate();
    }

    private GameObject CreatePart(string name, PrimitiveType primitive, Transform parent,
        Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Color color,
        float metallic, float smoothness)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = name;

        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
        {
            partCollider.enabled = false;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(partCollider);
            else
                Destroy(partCollider);
#else
            Destroy(partCollider);
#endif
        }

        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = localRotation;
        part.transform.localScale = localScale;
        SetColor(part.GetComponent<Renderer>(), color, metallic, smoothness);
        return part;
    }

    private void SetColor(Renderer target, Color color, float metallic, float smoothness)
    {
        if (target == null)
            return;

        GeneratedPartAppearance appearance = target.GetComponent<GeneratedPartAppearance>();
        if (appearance == null)
            appearance = target.gameObject.AddComponent<GeneratedPartAppearance>();
        appearance.SetAppearance(color, metallic, smoothness);
    }
}
