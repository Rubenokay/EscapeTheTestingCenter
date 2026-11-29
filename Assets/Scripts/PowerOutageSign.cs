using TMPro;
using UnityEngine;

public class PowerOutageSign : MonoBehaviour
{
    public string signText = "EXIT";
    public bool outageOnly = true;
    public bool useRedLight = true;
    public PowerOutageController powerOutageController;
    public Renderer panelRenderer;
    public Light signLight;
    public Color unlitPanelColor = new Color(0.18f, 0.02f, 0.02f);
    public Color litPanelColor = new Color(0.85f, 0.015f, 0.01f);
    public Color unlitTextColor = new Color(0.3f, 0.04f, 0.04f);
    public Color litTextColor = Color.white;
    public float lightIntensity = 3f;
    public float lightRange = 12f;
    public float fontSize = 72f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private MaterialPropertyBlock propertyBlock;
    private TextMeshPro label;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (panelRenderer == null)
            panelRenderer = GetComponentInChildren<Renderer>();

        if (useRedLight && signLight == null)
            signLight = GetComponent<Light>();

        if (useRedLight && signLight == null)
            signLight = gameObject.AddComponent<Light>();

        if (signLight != null)
        {
            signLight.type = LightType.Point;
            signLight.color = litPanelColor;
            signLight.range = lightRange;
            signLight.intensity = lightIntensity;
            signLight.shadows = LightShadows.None;
        }

        var textObject = new GameObject("Sign Text", typeof(TextMeshPro));
        textObject.transform.SetParent(transform, false);
        textObject.transform.localPosition = new Vector3(0f, 0f, 0.11f);
        textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        label = textObject.GetComponent<TextMeshPro>();
        label.text = signText;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        if (panelRenderer == null)
            Debug.LogError("Power outage sign requires a panel renderer.", this);
        if (label.font == null)
            Debug.LogError("Power outage sign could not load the LiberationSans SDF font.", this);
    }

    private void OnEnable()
    {
        if (!outageOnly)
        {
            SetLit(true);
            return;
        }

        if (powerOutageController == null)
            powerOutageController = FindAnyObjectByType<PowerOutageController>();

        if (powerOutageController == null)
        {
            Debug.LogError("Power outage sign requires a PowerOutageController.", this);
            SetLit(false);
            return;
        }

        powerOutageController.onPowerLost.AddListener(TurnOn);
        powerOutageController.onPowerRestored.AddListener(TurnOff);
        SetLit(powerOutageController.IsOutage);
    }

    private void OnDisable()
    {
        if (powerOutageController == null)
            return;

        powerOutageController.onPowerLost.RemoveListener(TurnOn);
        powerOutageController.onPowerRestored.RemoveListener(TurnOff);
    }

    public void TurnOn()
    {
        SetLit(true);
    }

    public void TurnOff()
    {
        SetLit(false);
    }

    private void SetLit(bool lit)
    {
        lit = !outageOnly || lit;

        if (panelRenderer != null)
        {
            panelRenderer.GetPropertyBlock(propertyBlock);
            Material material = panelRenderer.sharedMaterial;
            if (material != null)
            {
                if (material.HasProperty(BaseColorId))
                    propertyBlock.SetColor(BaseColorId, lit ? litPanelColor : unlitPanelColor);
                if (material.HasProperty(ColorId))
                    propertyBlock.SetColor(ColorId, lit ? litPanelColor : unlitPanelColor);
            }
            panelRenderer.SetPropertyBlock(propertyBlock);
        }

        if (label != null)
            label.color = lit ? litTextColor : unlitTextColor;

        if (signLight != null)
        {
            signLight.enabled = useRedLight && lit;
            signLight.intensity = lightIntensity;
            signLight.range = lightRange;
        }
    }
}
