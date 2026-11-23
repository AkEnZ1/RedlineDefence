
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CoreVisualState : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CoreHealth coreHealth;
    [SerializeField] private Renderer energyRenderer;
    [SerializeField] private Light energyLight;
    [SerializeField] private CoreEmergencyProtocol emergencyProtocol;

    [Header("Health Thresholds")]
    [SerializeField, Range(0f, 1f)]
    private float warningThreshold = 0.5f;

    [SerializeField, Range(0f, 1f)]
    private float criticalThreshold = 0.3f;

    [Header("State Colors")]
    [SerializeField]
    private Color healthyColor =
        new Color(0.1f, 0.85f, 1f);

    [SerializeField]
    private Color warningColor =
        new Color(1f, 0.55f, 0.1f);

    [SerializeField]
    private Color criticalColor =
        new Color(1f, 0.05f, 0.08f);

    [SerializeField]
    private Color destroyedColor =
        new Color(0.15f, 0.15f, 0.18f);

    [Header("Emission Intensity")]
    [SerializeField, Min(0f)]
    private float healthyEmission = 2f;

    [SerializeField, Min(0f)]
    private float warningEmission = 3f;

    [SerializeField, Min(0f)]
    private float criticalEmission = 4f;

    [Header("Optional Point Light")]
    [SerializeField, Min(0f)]
    private float healthyLightIntensity = 1f;

    [SerializeField, Min(0f)]
    private float warningLightIntensity = 1.5f;

    [SerializeField, Min(0f)]
    private float criticalLightIntensity = 2f;

    [Header("Emergency Pulse")]
    [SerializeField]
    private Color emergencyColor =
        new Color(1f, 0.02f, 0.04f);

    [SerializeField, Min(0.1f)]
    private float emergencyPulseFrequency = 3f;

    [SerializeField, Min(0f)]
    private float emergencyMinEmission = 3f;

    [SerializeField, Min(0f)]
    private float emergencyMaxEmission = 9f;

    [SerializeField, Min(0f)]
    private float emergencyMinLightIntensity = 2f;

    [SerializeField, Min(0f)]
    private float emergencyMaxLightIntensity = 5f;

    private MaterialPropertyBlock propertyBlock;
    private bool wasPulsing;

    private static readonly int BaseColorId =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ColorId =
        Shader.PropertyToID("_Color");

    private static readonly int EmissionColorId =
        Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (coreHealth == null)
        {
            coreHealth =
                FindFirstObjectByType<CoreHealth>();
        }

        if (emergencyProtocol == null)
        {
            emergencyProtocol =
                FindFirstObjectByType<CoreEmergencyProtocol>();
        }
    }

    private void OnEnable()
    {
        if (coreHealth == null)
        {
            Debug.LogWarning(
                "[CoreVisualState] CoreHealth not found.",
                this
            );

            return;
        }

        coreHealth.HealthChanged += OnHealthChanged;

        RefreshVisualState();
    }

    private void Start()
    {
        RefreshVisualState();
    }

    private void Update()
    {
        if (emergencyProtocol == null)
        {
            emergencyProtocol =
                FindFirstObjectByType<CoreEmergencyProtocol>();
        }

        bool shouldPulse =
            emergencyProtocol != null &&
            emergencyProtocol.IsActive &&
            coreHealth != null &&
            !coreHealth.IsDestroyed &&
            coreHealth.CurrentHealth > 0;

        if (shouldPulse)
        {
            wasPulsing = true;

            float pulse =
                0.5f + 0.5f * Mathf.Sin(
                    Time.time * emergencyPulseFrequency *
                    Mathf.PI * 2f
                );

            ApplyMaterialState(
                emergencyColor,
                Mathf.Lerp(
                    emergencyMinEmission,
                    emergencyMaxEmission,
                    pulse
                )
            );

            ApplyLightState(
                emergencyColor,
                Mathf.Lerp(
                    emergencyMinLightIntensity,
                    emergencyMaxLightIntensity,
                    pulse
                )
            );
        }
        else if (wasPulsing)
        {
            wasPulsing = false;
            RefreshVisualState();
        }
    }

    private void OnDisable()
    {
        if (coreHealth != null)
        {
            coreHealth.HealthChanged -= OnHealthChanged;
        }
    }

    private void OnHealthChanged(
        int currentHealth,
        int maxHealth)
    {
        UpdateVisualState(currentHealth, maxHealth);
    }

    private void RefreshVisualState()
    {
        if (coreHealth == null)
            return;

        UpdateVisualState(
            coreHealth.CurrentHealth,
            coreHealth.MaxHealth
        );
    }

    private void UpdateVisualState(
        int currentHealth,
        int maxHealth)
    {
        float healthRatio = maxHealth > 0
            ? Mathf.Clamp01(
                (float)currentHealth / maxHealth
            )
            : 0f;

        Color stateColor;
        float emissionIntensity;
        float lightIntensity;

        if (currentHealth <= 0)
        {
            stateColor = destroyedColor;
            emissionIntensity = 0f;
            lightIntensity = 0f;
        }
        else if (healthRatio <= criticalThreshold)
        {
            stateColor = criticalColor;
            emissionIntensity = criticalEmission;
            lightIntensity = criticalLightIntensity;
        }
        else if (healthRatio <= warningThreshold)
        {
            stateColor = warningColor;
            emissionIntensity = warningEmission;
            lightIntensity = warningLightIntensity;
        }
        else
        {
            stateColor = healthyColor;
            emissionIntensity = healthyEmission;
            lightIntensity = healthyLightIntensity;
        }

        ApplyMaterialState(
            stateColor,
            emissionIntensity
        );

        ApplyLightState(
            stateColor,
            lightIntensity
        );
    }

    private void ApplyMaterialState(
        Color stateColor,
        float emissionIntensity)
    {
        if (energyRenderer == null)
            return;

        Material material =
            energyRenderer.sharedMaterial;

        if (material == null)
            return;

        if (propertyBlock == null)
        {
            propertyBlock = new MaterialPropertyBlock();
        }

        energyRenderer.GetPropertyBlock(propertyBlock);

        if (material.HasProperty(BaseColorId))
        {
            propertyBlock.SetColor(
                BaseColorId,
                stateColor
            );
        }

        if (material.HasProperty(ColorId))
        {
            propertyBlock.SetColor(
                ColorId,
                stateColor
            );
        }

        if (material.HasProperty(EmissionColorId))
        {
            propertyBlock.SetColor(
                EmissionColorId,
                stateColor * emissionIntensity
            );
        }

        energyRenderer.SetPropertyBlock(propertyBlock);
    }

    private void ApplyLightState(
        Color stateColor,
        float intensity)
    {
        if (energyLight == null)
            return;

        energyLight.color = stateColor;
        energyLight.intensity = intensity;
        energyLight.enabled = intensity > 0f;
    }

#if UNITY_EDITOR

    private void OnValidate()
    {
        criticalThreshold = Mathf.Clamp(
            criticalThreshold,
            0f,
            warningThreshold
        );
    }

    [ContextMenu("DEBUG/Damage Core By 30")]
    private void DebugDamageCore()
    {
        if (!Application.isPlaying ||
            coreHealth == null)
        {
            return;
        }

        GameFlowManager gameFlow =
            FindFirstObjectByType<GameFlowManager>();

        if (gameFlow == null ||
            gameFlow.CurrentPhase != GamePhase.Combat)
        {
            Debug.LogWarning(
                "[CoreVisualState] Start combat first.",
                this
            );

            return;
        }

        coreHealth.TakeDamage(30);
    }

#endif
}
