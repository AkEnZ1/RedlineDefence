
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TurretOverheat))]
public sealed class TurretHeatGlow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Light indicatorLight;
    [SerializeField] private Transform indicatorTransform;

    [Header("Visual Settings")]
    [SerializeField] private Color warmColor = new Color(1f, 0.48f, 0.08f);
    [SerializeField] private Color hotColor = new Color(1f, 0.06f, 0.04f);
    [SerializeField, Min(0f)] private float maxEmission = 5f;
    [SerializeField, Min(0f)] private float maxLightIntensity = 2f;
    [SerializeField, Min(0.1f)] private float pulseFrequency = 4f;

    private TurretOverheat overheat;
    private MaterialPropertyBlock propertyBlock;
    private Vector3 originalScale;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        overheat = GetComponent<TurretOverheat>();
        propertyBlock = new MaterialPropertyBlock();

        if (indicatorTransform != null)
            originalScale = indicatorTransform.localScale;

        HideGlow();
    }

    private void Update()
    {
        if (overheat == null)
            return;

        float heat01 = overheat.Heat01;

        if (heat01 <= 0.01f)
        {
            HideGlow();
            return;
        }

        Color color = Color.Lerp(warmColor, hotColor, heat01);
        float pulse = overheat.IsOverheated
            ? 0.5f + 0.5f * Mathf.Sin(Time.time * pulseFrequency * Mathf.PI * 2f)
            : 1f;

        if (indicatorRenderer != null)
        {
            indicatorRenderer.enabled = true;
            indicatorRenderer.GetPropertyBlock(propertyBlock);

            Material sharedMaterial = indicatorRenderer.sharedMaterial;
            if (sharedMaterial != null)
            {
                if (sharedMaterial.HasProperty(BaseColorId))
                    propertyBlock.SetColor(BaseColorId, color);

                if (sharedMaterial.HasProperty(ColorId))
                    propertyBlock.SetColor(ColorId, color);

                if (sharedMaterial.HasProperty(EmissionColorId))
                {
                    propertyBlock.SetColor(
                        EmissionColorId,
                        color * maxEmission * heat01 * pulse
                    );
                }
            }

            indicatorRenderer.SetPropertyBlock(propertyBlock);
        }

        if (indicatorLight != null)
        {
            indicatorLight.enabled = true;
            indicatorLight.color = color;
            indicatorLight.intensity = maxLightIntensity * heat01 * pulse;
        }

        if (indicatorTransform != null)
        {
            indicatorTransform.localScale = originalScale *
                (1f + (overheat.IsOverheated ? 0.12f * pulse : 0f));
        }
    }

    private void HideGlow()
    {
        if (indicatorRenderer != null)
            indicatorRenderer.enabled = false;

        if (indicatorLight != null)
            indicatorLight.enabled = false;

        if (indicatorTransform != null)
            indicatorTransform.localScale = originalScale;
    }

    private void OnDisable()
    {
        HideGlow();
    }
}
