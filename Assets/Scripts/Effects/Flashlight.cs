using TMPro;
using UnityEngine;

/// <summary>
/// Press F to toggle a flashlight. The battery drains while it's on, the beam
/// starts flickering when it gets low, and it dies at 0%. Pick up batteries to recharge.
/// Put it on the Main Camera.
/// </summary>
public class Flashlight : MonoBehaviour
{
    [Header("Controls")]
    public KeyCode toggleKey = KeyCode.F;
    public bool startOn = false;

    [Header("Beam")]
    public Color beamColor = new Color(1f, 0.95f, 0.85f);
    public float intensity = 20f;
    public float range = 25f;
    public float spotAngle = 55f;
    public Vector3 offset = new Vector3(0.25f, -0.2f, 0.1f);

    [Header("Battery")]
    [Range(0f, 100f)] public float battery = 100f;
    [Tooltip("Percent drained per second while on (1 = about 100 seconds of light).")]
    public float drainPerSecond = 1f;
    [Range(0f, 100f)] public float lowBatteryPercent = 20f;

    [Header("UI")]
    public bool showBatteryUI = true;

    public bool IsOn { get; private set; }
    public float Battery => battery;

    private Light beam;
    private TextMeshProUGUI batteryText;
    private float flickerTimer;
    private float flickerValue = 1f;
    private float glitchUntil;

    void Awake()
    {
        var go = new GameObject("Flashlight Beam");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = offset;
        beam = go.AddComponent<Light>();
        beam.type = LightType.Spot;
        beam.color = beamColor;
        beam.range = range;
        beam.spotAngle = spotAngle;
        beam.innerSpotAngle = spotAngle * 0.45f;
        beam.shadows = LightShadows.Soft;
        beam.enabled = false;

        if (showBatteryUI) batteryText = CreateUI();
        SetOn(startOn);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (!IsOn && battery <= 0f) Flash("NO BATTERY");
            else SetOn(!IsOn);
        }

        if (IsOn)
        {
            battery = Mathf.Max(0f, battery - drainPerSecond * Time.deltaTime);
            if (battery <= 0f) SetOn(false);
        }

        UpdateBeam();
        UpdateUI();
    }

    public void SetOn(bool on)
    {
        IsOn = on && battery > 0f;
        if (beam != null) beam.enabled = IsOn;
    }

    /// <summary>Adds charge (from a battery pickup).</summary>
    public void AddBattery(float amount)
    {
        battery = Mathf.Clamp(battery + amount, 0f, 100f);
    }

    /// <summary>Makes the beam stutter for a moment (used when the TA is near).</summary>
    public void Glitch(float duration)
    {
        glitchUntil = Mathf.Max(glitchUntil, Time.time + duration);
    }

    private void UpdateBeam()
    {
        if (!IsOn) return;

        bool low = battery <= lowBatteryPercent;
        bool glitching = Time.time < glitchUntil;

        flickerTimer -= Time.deltaTime;
        if (flickerTimer <= 0f)
        {
            if (glitching)
            {
                flickerValue = Random.value < 0.5f ? Random.Range(0f, 0.1f) : Random.Range(0.6f, 1f);
                flickerTimer = Random.Range(0.03f, 0.09f);
            }
            else if (low)
            {
                // the lower the battery, the more it sputters
                float chance = Mathf.Lerp(0.35f, 0.05f, battery / Mathf.Max(1f, lowBatteryPercent));
                flickerValue = Random.value < chance ? Random.Range(0f, 0.3f) : Random.Range(0.5f, 0.8f);
                flickerTimer = Random.Range(0.04f, 0.25f);
            }
            else
            {
                flickerValue = 1f;
                flickerTimer = 0.2f;
            }
        }

        beam.intensity = intensity * flickerValue;
    }

    // ---------- UI ----------
    private float flashUntil;
    private string flashText;

    private void Flash(string text)
    {
        flashText = text;
        flashUntil = Time.time + 1.5f;
    }

    private void UpdateUI()
    {
        if (batteryText == null) return;
        int pct = Mathf.CeilToInt(battery);
        string state = IsOn ? "ON" : "OFF";
        batteryText.text = Time.time < flashUntil
            ? $"{flashText}"
            : $"[{toggleKey}] Flashlight {state}   Battery {pct}%";
        batteryText.color = battery <= lowBatteryPercent ? new Color(1f, 0.3f, 0.25f) : new Color(0.85f, 0.85f, 0.85f);
    }

    private TextMeshProUGUI CreateUI()
    {
        var canvasGo = new GameObject("Flashlight UI");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var textGo = new GameObject("Battery Text", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);
        var rt = (RectTransform)textGo.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(40f, 40f);
        rt.sizeDelta = new Vector2(700f, 60f);

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 28;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.raycastTarget = false;
        return tmp;
    }
}
