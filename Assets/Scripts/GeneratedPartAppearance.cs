using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class GeneratedPartAppearance : MonoBehaviour
{
    [SerializeField] private Color color = Color.white;
    [SerializeField, Range(0f, 1f)] private float metallic;
    [SerializeField, Range(0f, 1f)] private float smoothness;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

    private MaterialPropertyBlock propertyBlock;

    private void OnEnable()
    {
        ApplyAppearance();
    }

    private void OnValidate()
    {
        ApplyAppearance();
    }

    public void SetAppearance(Color partColor, float partMetallic, float partSmoothness)
    {
        color = partColor;
        metallic = partMetallic;
        smoothness = partSmoothness;
        ApplyAppearance();
    }

    private void ApplyAppearance()
    {
        Renderer target = GetComponent<Renderer>();
        if (target == null || target.sharedMaterial == null)
            return;

        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();

        propertyBlock.Clear();
        target.GetPropertyBlock(propertyBlock);
        Material material = target.sharedMaterial;
        if (material.HasProperty(BaseColorId)) propertyBlock.SetColor(BaseColorId, color);
        if (material.HasProperty(ColorId)) propertyBlock.SetColor(ColorId, color);
        if (material.HasProperty(MetallicId)) propertyBlock.SetFloat(MetallicId, metallic);
        if (material.HasProperty(SmoothnessId)) propertyBlock.SetFloat(SmoothnessId, smoothness);
        target.SetPropertyBlock(propertyBlock);
    }
}
