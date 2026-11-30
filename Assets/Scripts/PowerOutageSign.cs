using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class PowerOutageSign : MonoBehaviour
{
    public string signText = "EXIT";
    public PowerOutageController powerOutageController;
    public Renderer panelRenderer;
    public Light signLight;
    public Color unlitPanelColor = new Color(0.06f, 0.005f, 0.005f);
    public Color litPanelColor = new Color(0.85f, 0.015f, 0.01f);
    public Color unlitTextColor = new Color(0.15f, 0.015f, 0.012f);
    public Color litTextColor = Color.white;
    public float lightIntensity = 8f;
    public float lightRange = 12f;
    public float fontSize = 48f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private MaterialPropertyBlock propertyBlock;
    private TextMeshPro label;
    [SerializeField, HideInInspector] private float lastAppliedFontSize;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (panelRenderer == null)
            panelRenderer = GetComponentInChildren<Renderer>();

        if (signLight == null)
            signLight = GetComponent<Light>();

        if (signLight == null)
            signLight = gameObject.AddComponent<Light>();

        if (signLight != null)
        {
            signLight.type = LightType.Point;
            signLight.color = litPanelColor;
            signLight.range = lightRange;
            signLight.intensity = lightIntensity;
            signLight.shadows = LightShadows.None;
        }

        CreateOrUpdateLabel();

        if (panelRenderer == null)
            Debug.LogError("Power outage sign requires a panel renderer.", this);
        if (label == null || label.font == null)
            Debug.LogError("Power outage sign could not load the LiberationSans SDF font.", this);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying)
            return;

        EditorApplication.delayCall -= CreateEditorLabel;
        EditorApplication.delayCall += CreateEditorLabel;
    }

    private void CreateEditorLabel()
    {
        if (this == null || Application.isPlaying ||
            EditorApplication.isPlayingOrWillChangePlaymode || !gameObject.scene.IsValid())
            return;

        bool created = transform.Find("Sign Text") == null;
        float previousFontSize = lastAppliedFontSize;
        CreateOrUpdateLabel();
        if (label == null)
            return;

        label.color = litTextColor;
        label.ForceMeshUpdate();
        if (created || !Mathf.Approximately(previousFontSize, lastAppliedFontSize))
        {
            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
    }
#endif

    private void CreateOrUpdateLabel()
    {
        Transform existingText = transform.Find("Sign Text");
        bool created = existingText == null;
        GameObject textObject = !created
            ? existingText.gameObject
            : new GameObject("Sign Text", typeof(TextMeshPro));
        if (textObject.transform.parent != transform)
            textObject.transform.SetParent(transform, false);
        if (created)
        {
            textObject.transform.localPosition = new Vector3(0f, 0f, 0.51f);
            textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Vector3 scale = transform.lossyScale;
            textObject.transform.localScale = new Vector3(
                1f / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
                1f / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
                1f / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
        }

        label = textObject.GetComponent<TextMeshPro>();
        if (label == null)
            label = textObject.AddComponent<TextMeshPro>();

        label.text = signText;
        label.alignment = TextAlignmentOptions.Center;
        if (created || !Mathf.Approximately(lastAppliedFontSize, fontSize))
        {
            label.fontSize = fontSize;
            lastAppliedFontSize = fontSize;
        }
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null)
            label.font = font;

        label.ForceMeshUpdate();
    }

    private void OnEnable()
    {
        if (powerOutageController == null)
            powerOutageController = FindAnyObjectByType<PowerOutageController>();

        if (powerOutageController == null)
        {
            Debug.LogError("Power outage sign requires a PowerOutageController.", this);
            SetLit(false);
            return;
        }

        powerOutageController.onExitPowerRestored.AddListener(TurnOn);
        SetLit(powerOutageController.ExitPowerRestored);
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        EditorApplication.delayCall -= CreateEditorLabel;
#endif
        if (powerOutageController == null)
            return;

        powerOutageController.onExitPowerRestored.RemoveListener(TurnOn);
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
                if (material.HasProperty(EmissionColorId))
                    propertyBlock.SetColor(EmissionColorId, lit ? litPanelColor * 1.5f : Color.black);
            }
            panelRenderer.SetPropertyBlock(propertyBlock);
        }

        if (label != null)
            label.color = lit ? litTextColor : unlitTextColor;

        if (signLight != null)
        {
            signLight.enabled = lit;
            signLight.color = litPanelColor;
            signLight.intensity = lightIntensity;
            signLight.range = lightRange;
        }
    }
}
