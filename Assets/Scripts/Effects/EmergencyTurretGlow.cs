
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EmergencyTurretGlow : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private CoreEmergencyProtocol emergencyProtocol;

    [SerializeField]
    private Renderer indicatorRenderer;

    [SerializeField]
    private Light indicatorLight;

    [SerializeField]
    private Transform indicatorTransform;

    [Header("Glow Settings")]
    [SerializeField]
    private Color glowColor =
        new Color(1f, 0.05f, 0.08f);

    [SerializeField, Min(0.1f)]
    private float pulseFrequency = 3f;

    [SerializeField, Min(0f)]
    private float minEmission = 2f;

    [SerializeField, Min(0f)]
    private float maxEmission = 8f;

    [SerializeField, Min(0f)]
    private float minLightIntensity = 1f;

    [SerializeField, Min(0f)]
    private float maxLightIntensity = 3f;

    [SerializeField, Range(0f, 0.5f)]
    private float scalePulseAmount = 0.15f;

    private MaterialPropertyBlock propertyBlock;
    private Vector3 originalScale;

    private bool wasActive;

    private static readonly int BaseColorId =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ColorId =
        Shader.PropertyToID("_Color");

    private static readonly int EmissionColorId =
        Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (indicatorTransform != null)
        {
            originalScale =
                indicatorTransform.localScale;
        }

        if (emergencyProtocol == null)
        {
            emergencyProtocol =
                FindFirstObjectByType<CoreEmergencyProtocol>();
        }

        HideGlow();
    }

    private void Update()
    {
        if (emergencyProtocol == null)
        {
            emergencyProtocol =
                FindFirstObjectByType<CoreEmergencyProtocol>();
        }

        bool isActive =
            emergencyProtocol != null &&
            emergencyProtocol.IsActive;

        if (!isActive)
        {
            if (wasActive)
            {
                HideGlow();
            }

            wasActive = false;
            return;
        }

        if (!wasActive)
        {
            if (indicatorRenderer != null)
            {
                indicatorRenderer.enabled = true;
            }

            if (indicatorLight != null)
            {
                indicatorLight.enabled = true;
            }
        }

        float pulse =
            0.5f + 0.5f * Mathf.Sin(
                Time.time * pulseFrequency *
                Mathf.PI * 2f
            );

        float emission =
            Mathf.Lerp(
                minEmission,
                maxEmission,
                pulse
            );

        if (indicatorRenderer != null)
        {
            indicatorRenderer.GetPropertyBlock(
                propertyBlock
            );

            propertyBlock.SetColor(
                BaseColorId,
                glowColor
            );

            propertyBlock.SetColor(
                ColorId,
                glowColor
            );

            propertyBlock.SetColor(
                EmissionColorId,
                glowColor * emission
            );

            indicatorRenderer.SetPropertyBlock(
                propertyBlock
            );
        }

        if (indicatorLight != null)
        {
            indicatorLight.color = glowColor;

            indicatorLight.intensity =
                Mathf.Lerp(
                    minLightIntensity,
                    maxLightIntensity,
                    pulse
                );
        }

        if (indicatorTransform != null)
        {
            float scaleMultiplier =
                1f + pulse * scalePulseAmount;

            indicatorTransform.localScale =
                originalScale * scaleMultiplier;
        }

        wasActive = true;
    }

    private void HideGlow()
    {
        if (indicatorRenderer != null)
        {
            indicatorRenderer.enabled = false;
        }

        if (indicatorLight != null)
        {
            indicatorLight.enabled = false;
        }

        if (indicatorTransform != null)
        {
            indicatorTransform.localScale =
                originalScale;
        }
    }

    private void OnDisable()
    {
        HideGlow();
        wasActive = false;
    }
}
