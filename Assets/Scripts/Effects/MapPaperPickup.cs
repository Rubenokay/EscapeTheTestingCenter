using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MapPaperPickup : MonoBehaviour, IInteractable
{
    private const float RoomWest = -69.5f;
    private const float RoomEast = 91.5f;
    private const float RoomSouth = -109.5f;
    private const float RoomNorth = 70.5f;

    private static Sprite defaultUiSprite;
    private static bool uiSpriteLoadAttempted;

    private Vector3 fusePosition;
    private Vector3 breakerPosition;
    private bool hasFusePosition;
    private bool hasBreakerPosition;
    private Vector3 keycardPosition;
    private bool hasKeycardPosition;
    private bool mapOpen;
    private bool collected;
    public KeyCode reopenKey = KeyCode.M;
    private bool previousPlayerInteractionEnabled;
    private bool previousMouseLookEnabled;
    private float previousTimeScale;
    private CursorLockMode previousCursorLockState;
    private bool previousCursorVisible;
    private PlayerInteraction player;
    private MouseLook mouseLook;
    private GameObject mapCanvas;

    private void Awake()
    {
        FusePickup fuse = FindAnyObjectByType<FusePickup>();
        if (fuse != null)
        {
            fusePosition = fuse.transform.position;
            hasFusePosition = true;
        }

        GameObject keycard = GameObject.Find("Keycard");
        if (keycard != null)
        {
            keycardPosition = keycard.transform.position;
            hasKeycardPosition = true;
        }

        BreakerBox breaker = FindAnyObjectByType<BreakerBox>();
        if (breaker != null)
        {
            breakerPosition = breaker.transform.position;
            hasBreakerPosition = true;
        }
    }

    public string GetPrompt(PlayerInteraction player) => "Press E to pick up the map";

    public void Interact(PlayerInteraction interactingPlayer)
    {
        if (mapOpen || interactingPlayer == null)
            return;

        player = interactingPlayer;
        mouseLook = player.GetComponent<MouseLook>();
        previousPlayerInteractionEnabled = player.enabled;
        previousMouseLookEnabled = mouseLook != null && mouseLook.enabled;
        previousTimeScale = Time.timeScale;
        previousCursorLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        player.enabled = false;
        if (mouseLook != null)
            mouseLook.enabled = false;

        foreach (Renderer itemRenderer in GetComponentsInChildren<Renderer>())
            itemRenderer.enabled = false;
        foreach (Collider itemCollider in GetComponentsInChildren<Collider>())
            itemCollider.enabled = false;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        mapOpen = true;
        mapCanvas = CreateMapCanvas(player.transform.position);
    }

    private void Update()
    {
        if (mapOpen && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(reopenKey)))
        {
            CloseMap();
            return;
        }

        // once picked up, M opens it again from anywhere
        if (collected && !mapOpen && Input.GetKeyDown(reopenKey))
        {
            if (player == null) player = FindAnyObjectByType<PlayerInteraction>();
            GameManager gm = FindAnyObjectByType<GameManager>();
            if (player != null && (gm == null || !gm.GameEnded))
                Interact(player);
        }
    }

    private void OnDestroy()
    {
        if (!mapOpen)
            return;

        mapOpen = false;
        if (mapCanvas != null)
            Destroy(mapCanvas);
        RestoreGameState();
    }

    private void CloseMap()
    {
        mapOpen = false;
        if (mapCanvas != null)
            Destroy(mapCanvas);

        RestoreGameState();

        // keep the map in your pocket instead of destroying it
        if (!collected)
        {
            collected = true;
            if (player != null) player.ShowMessage($"Map saved - press {reopenKey} to look at it again", 3f);
        }
    }

    private void RestoreGameState()
    {
        if (player != null)
            player.enabled = previousPlayerInteractionEnabled;
        if (mouseLook != null)
            mouseLook.enabled = previousMouseLookEnabled;

        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLockState;
        Cursor.visible = previousCursorVisible;
    }

    private GameObject CreateMapCanvas(Vector3 playerPosition)
    {
        var canvasObject = new GameObject("Keycard, Fuse and Breaker Map UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.AddComponent<GraphicRaycaster>();

        Image dimmer = CreateImage(canvas.transform, "Map Dimmer",
            Vector2.zero, Vector2.zero, new Color(0.025f, 0.035f, 0.04f, 0.88f));
        dimmer.rectTransform.anchorMin = Vector2.zero;
        dimmer.rectTransform.anchorMax = Vector2.one;
        dimmer.rectTransform.offsetMin = Vector2.zero;
        dimmer.rectTransform.offsetMax = Vector2.zero;

        CreateImage(canvas.transform, "Map Paper Shadow",
            new Vector2(0f, -8f), new Vector2(1510f, 930f), new Color(0.025f, 0.035f, 0.04f));
        Image paper = CreateImage(canvas.transform, "Map Paper",
            Vector2.zero, new Vector2(1480f, 900f), new Color(0.88f, 0.83f, 0.7f));
        Transform paperTransform = paper.transform;

        CreateText(paperTransform, "Map Title", "EMERGENCY FACILITIES MAP",
            new Vector2(0f, 350f), new Vector2(1320f, 66f), 44f,
            new Color(0.08f, 0.14f, 0.16f), TextAlignmentOptions.Center, FontStyles.Bold);
        CreateText(paperTransform, "Map Subtitle", "UTD TESTING CENTER  /  STAFF COPY",
            new Vector2(0f, 286f), new Vector2(1320f, 42f), 22f,
            new Color(0.3f, 0.28f, 0.23f), TextAlignmentOptions.Center, FontStyles.Bold);

        RectTransform mapCard = CreateImage(paperTransform, "Map Card",
            new Vector2(-260f, -22f), new Vector2(650f, 640f),
            new Color(0.79f, 0.75f, 0.65f)).rectTransform;
        RectTransform legendCard = CreateImage(paperTransform, "Map Legend Card",
            new Vector2(357f, -22f), new Vector2(455f, 640f),
            new Color(0.82f, 0.78f, 0.68f)).rectTransform;

        Image roomBorder = CreateImage(mapCard, "Room Border",
            new Vector2(0f, -4f), new Vector2(484f, 546f),
            new Color(0.12f, 0.18f, 0.18f));
        Image roomImage = CreateImage(roomBorder.transform, "Room Interior",
            Vector2.zero, new Vector2(466f, 528f), new Color(0.69f, 0.72f, 0.64f));
        RectTransform room = roomImage.rectTransform;

        AddMapGrid(room);
        Vector2 roomSize = roomImage.rectTransform.sizeDelta;
        Vector2 playerMapPosition = WorldToMapPosition(playerPosition, roomSize);
        Vector2 fuseMapPosition = hasFusePosition
            ? WorldToMapPosition(fusePosition, roomSize)
            : Vector2.zero;
        Vector2 breakerMapPosition = hasBreakerPosition
            ? WorldToMapPosition(breakerPosition, roomSize)
            : Vector2.zero;
        Vector2 keycardMapPosition = hasKeycardPosition
            ? WorldToMapPosition(keycardPosition, roomSize)
            : Vector2.zero;
        bool keycardCollected = player != null && player.hasKeycard;
        Vector2 entranceMapPosition = WorldToMapPosition(
            new Vector3(11f, 0f, 69.5f), roomSize);

        if (hasFusePosition)
            CreateRouteLine(room, playerMapPosition, fuseMapPosition, new Color(0.91f, 0.43f, 0.12f, 0.8f));
        if (hasFusePosition && hasBreakerPosition)
            CreateRouteLine(room, fuseMapPosition, breakerMapPosition, new Color(0.12f, 0.48f, 0.3f, 0.8f));

        CreateMapMarker(room, "E", entranceMapPosition, new Color(0.43f, 0.32f, 0.22f));
        CreateMapMarker(room, "P", playerMapPosition, new Color(0.12f, 0.38f, 0.68f));
        if (hasKeycardPosition && !keycardCollected)
            CreateMapMarker(room, "K", keycardMapPosition, new Color(0.78f, 0.6f, 0.08f));
        if (hasFusePosition)
            CreateMapMarker(room, "F", fuseMapPosition, new Color(0.91f, 0.37f, 0.08f));
        if (hasBreakerPosition)
            CreateMapMarker(room, "B", breakerMapPosition, new Color(0.08f, 0.48f, 0.24f));

        CreateText(mapCard, "North Label", "NORTH", new Vector2(0f, 294f),
            new Vector2(150f, 28f), 18f, new Color(0.18f, 0.25f, 0.24f),
            TextAlignmentOptions.Center, FontStyles.Bold);
        CreateText(mapCard, "West Label", "WEST", new Vector2(-283f, -4f),
            new Vector2(64f, 28f), 16f, new Color(0.18f, 0.25f, 0.24f),
            TextAlignmentOptions.Center, FontStyles.Bold);
        CreateText(mapCard, "East Label", "EAST", new Vector2(283f, -4f),
            new Vector2(64f, 28f), 16f, new Color(0.18f, 0.25f, 0.24f),
            TextAlignmentOptions.Center, FontStyles.Bold);
        CreateText(mapCard, "South Label", "SOUTH", new Vector2(0f, -300f),
            new Vector2(150f, 28f), 18f, new Color(0.18f, 0.25f, 0.24f),
            TextAlignmentOptions.Center, FontStyles.Bold);

        CreateText(legendCard, "Legend Title", "MAP KEY",
            new Vector2(0f, 265f), new Vector2(390f, 46f), 28f,
            new Color(0.08f, 0.14f, 0.16f), TextAlignmentOptions.Center, FontStyles.Bold);
        AddLegendItem(legendCard, "Player Legend", "P", "YOU ARE HERE",
            "Current position", new Vector2(-162f, 190f), new Color(0.12f, 0.38f, 0.68f));
        AddLegendItem(legendCard, "Keycard Legend", "K", "EXIT KEYCARD",
            keycardCollected ? "Already collected"
                : (hasKeycardPosition ? DescribeLocation(keycardPosition) : "Location unavailable"),
            new Vector2(-162f, 100f), new Color(0.78f, 0.6f, 0.08f));
        AddLegendItem(legendCard, "Fuse Legend", "F", "SPARE FUSE",
            hasFusePosition ? DescribeLocation(fusePosition) : "Location unavailable",
            new Vector2(-162f, 10f), new Color(0.91f, 0.37f, 0.08f));
        AddLegendItem(legendCard, "Breaker Legend", "B", "BREAKER BOX",
            hasBreakerPosition ? DescribeLocation(breakerPosition) : "Location unavailable",
            new Vector2(-162f, -80f), new Color(0.08f, 0.48f, 0.24f));

        CreateText(legendCard, "Power Instructions",
            "1. Find the keycard.\n2. Find the fuse.\n3. Install it at the breaker.\n4. Get to the exit.",
            new Vector2(0f, -210f), new Vector2(390f, 160f), 22f,
            new Color(0.17f, 0.2f, 0.19f), TextAlignmentOptions.Left, FontStyles.Normal);
        CreateText(paperTransform, "Close Instruction", $"Press ESC or {reopenKey} to close the map",
            new Vector2(0f, -408f), new Vector2(700f, 44f), 21f,
            new Color(0.27f, 0.24f, 0.2f), TextAlignmentOptions.Center, FontStyles.Bold);

        return canvasObject;
    }

    private static void AddMapGrid(RectTransform room)
    {
        Color gridColor = new Color(0.2f, 0.25f, 0.22f, 0.16f);
        Vector2 size = room.sizeDelta;
        for (int i = 1; i < 5; i++)
        {
            float x = Mathf.Lerp(-size.x * 0.4f, size.x * 0.4f, i / 5f);
            CreateImage(room, "Map Grid Vertical", new Vector2(x, 0f),
                new Vector2(1f, size.y * 0.94f), gridColor);
            float y = Mathf.Lerp(-size.y * 0.4f, size.y * 0.4f, i / 5f);
            CreateImage(room, "Map Grid Horizontal", new Vector2(0f, y),
                new Vector2(size.x * 0.94f, 1f), gridColor);
        }

        for (int row = 0; row < 5; row++)
        {
            float y = (row - 2) * 70f;
            for (int column = 0; column < 7; column++)
            {
                float x = (column - 3) * 48f;
                CreateImage(room, "Testing Desk Symbol", new Vector2(x, y),
                    new Vector2(24f, 10f), new Color(0.24f, 0.3f, 0.28f, 0.55f));
            }
        }

        for (int i = 0; i < 4; i++)
        {
            float y = (i - 1.5f) * 98f;
            CreateImage(room, "West Wall Color Marker", new Vector2(-size.x * 0.47f, y),
                new Vector2(8f, 28f), i % 2 == 0 ? new Color(0.91f, 0.37f, 0.08f) : new Color(0.08f, 0.48f, 0.24f));
            CreateImage(room, "East Wall Color Marker", new Vector2(size.x * 0.47f, y),
                new Vector2(8f, 28f), i % 2 == 0 ? new Color(0.08f, 0.48f, 0.24f) : new Color(0.91f, 0.37f, 0.08f));
        }
    }

    private static void AddLegendItem(RectTransform parent, string name, string symbol,
        string title, string description, Vector2 position, Color color)
    {
        const float markerSize = 42f;
        const float markerTextGap = 12f;
        const float textWidth = 310f;
        float textX = position.x + markerSize * 0.5f + markerTextGap + textWidth * 0.5f;

        Image marker = CreateImage(parent, name + " Marker",
            position, new Vector2(markerSize, markerSize), color);
        CreateText(marker.transform, name + " Symbol", symbol, Vector2.zero,
            new Vector2(markerSize, markerSize), 22f, Color.white,
            TextAlignmentOptions.Center, FontStyles.Bold);
        CreateText(parent, name + " Title", title,
            new Vector2(textX, position.y + 10f), new Vector2(textWidth, 32f), 21f,
            new Color(0.1f, 0.15f, 0.15f), TextAlignmentOptions.Left, FontStyles.Bold);
        CreateText(parent, name + " Description", description,
            new Vector2(textX, position.y - 20f), new Vector2(textWidth, 28f), 17f,
            new Color(0.28f, 0.28f, 0.24f), TextAlignmentOptions.Left, FontStyles.Normal);
    }

    private static Vector2 WorldToMapPosition(Vector3 worldPosition, Vector2 mapSize)
    {
        float x = Mathf.InverseLerp(RoomWest, RoomEast, worldPosition.x) - 0.5f;
        float y = Mathf.InverseLerp(RoomSouth, RoomNorth, worldPosition.z) - 0.5f;
        return new Vector2(x * mapSize.x, y * mapSize.y);
    }

    private static string DescribeLocation(Vector3 position)
    {
        string side = position.x < (RoomWest + RoomEast) * 0.5f ? "WEST" : "EAST";
        string half = position.z < (RoomSouth + RoomNorth) * 0.5f ? "SOUTH" : "NORTH";
        return side + " SIDE / " + half + " HALF";
    }

    private static void CreateRouteLine(RectTransform parent, Vector2 start, Vector2 end, Color color)
    {
        Vector2 delta = end - start;
        Image line = CreateImage(parent, "Map Route",
            (start + end) * 0.5f, new Vector2(delta.magnitude, 5f), color);
        line.rectTransform.localRotation = Quaternion.Euler(
            0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    private static void CreateMapMarker(RectTransform parent, string symbol, Vector2 position, Color color)
    {
        Image marker = CreateImage(parent, symbol + " Map Marker",
            position, new Vector2(34f, 34f), color);
        CreateText(marker.transform, symbol + " Marker Label", symbol, Vector2.zero,
            new Vector2(34f, 34f), 19f, Color.white,
            TextAlignmentOptions.Center, FontStyles.Bold);
    }

    private static Image CreateImage(Transform parent, string name,
        Vector2 position, Vector2 size, Color color)
    {
        RectTransform rect = CreateRect(parent, name, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        if (!uiSpriteLoadAttempted)
        {
            defaultUiSprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            uiSpriteLoadAttempted = true;
            if (defaultUiSprite == null)
                Debug.LogError("The map UI could not load Unity's built-in UI sprite.");
        }
        if (defaultUiSprite != null)
            image.sprite = defaultUiSprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string value,
        Vector2 position, Vector2 size, float fontSize, Color color,
        TextAlignmentOptions alignment, FontStyles style)
    {
        RectTransform rect = CreateRect(parent, name, position, size);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateRect(Transform parent, string name,
        Vector2 position, Vector2 size)
    {
        var rectObject = new GameObject(name, typeof(RectTransform));
        RectTransform rect = rectObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
