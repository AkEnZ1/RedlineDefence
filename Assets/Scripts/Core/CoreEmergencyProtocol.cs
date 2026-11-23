
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CoreEmergencyProtocol : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CoreHealth coreHealth;
    [SerializeField] private GameFlowManager gameFlowManager;

    [Header("Emergency Settings")]
    [SerializeField, Range(0.01f, 1f)]
    private float criticalHealthRatio = 0.3f;

    [SerializeField, Min(0f)]
    private float bonusDamagePercent = 30f;

    [SerializeField, Min(0.1f)]
    private float durationSeconds = 10f;

    [Header("Runtime State - do not edit during Play")]
    [SerializeField] private bool isActive;
    [SerializeField] private bool hasTriggeredThisCombat;
    [SerializeField] private float remainingSeconds;

    public bool IsActive => isActive;
    public float RemainingSeconds => remainingSeconds;
    public bool HasTriggeredThisCombat => hasTriggeredThisCombat;

    private void Awake()
    {
        if (coreHealth == null)
            coreHealth = FindFirstObjectByType<CoreHealth>();

        if (gameFlowManager == null)
            gameFlowManager = FindFirstObjectByType<GameFlowManager>();
    }

    private void OnEnable()
    {
        if (coreHealth == null)
            coreHealth = FindFirstObjectByType<CoreHealth>();

        if (gameFlowManager == null)
            gameFlowManager = FindFirstObjectByType<GameFlowManager>();

        if (coreHealth == null || gameFlowManager == null)
        {
            Debug.LogError(
                "[CoreEmergencyProtocol] CoreHealth or GameFlowManager " +
                "is not assigned. Assign both references in Inspector.",
                this
            );

            enabled = false;
            return;
        }

        coreHealth.HealthChanged += OnHealthChanged;
        gameFlowManager.PhaseChanged += OnPhaseChanged;

        if (gameFlowManager.CurrentPhase == GamePhase.Combat)
        {
            TryActivate(coreHealth.CurrentHealth, coreHealth.MaxHealth);
        }
    }

    private void Update()
    {
        if (!isActive)
            return;

        if (gameFlowManager == null ||
            gameFlowManager.CurrentPhase != GamePhase.Combat)
        {
            StopProtocol();
            return;
        }

        remainingSeconds = Mathf.Max(
            0f,
            remainingSeconds - Time.deltaTime
        );

        if (remainingSeconds <= 0f)
            StopProtocol();
    }

    private void OnHealthChanged(int currentHealth, int maxHealth)
    {
        TryActivate(currentHealth, maxHealth);
    }

    private void OnPhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Combat)
        {
            TryActivate(coreHealth.CurrentHealth, coreHealth.MaxHealth);
            return;
        }

        StopProtocol();

        if (phase == GamePhase.Preparation)
            hasTriggeredThisCombat = false;
    }

    private void TryActivate(int currentHealth, int maxHealth)
    {
        if (isActive || hasTriggeredThisCombat)
            return;

        if (gameFlowManager == null ||
            gameFlowManager.CurrentPhase != GamePhase.Combat)
            return;

        if (currentHealth <= 0 || maxHealth <= 0 || coreHealth.IsDestroyed)
            return;

        float healthRatio = (float)currentHealth / maxHealth;

        if (healthRatio > criticalHealthRatio)
            return;

        hasTriggeredThisCombat = true;
        isActive = true;
        remainingSeconds = durationSeconds;

        float damageMultiplier = 1f + bonusDamagePercent / 100f;
        ApplyDamageMultiplier(damageMultiplier);

        Debug.Log(
            $"[CoreEmergencyProtocol] АКТИВИРОВАН! " +
            $"Ядро: {currentHealth}/{maxHealth} HP. " +
            $"Бонус к урону: +{bonusDamagePercent:0.#}%. " +
            $"Длительность: {durationSeconds:0.#} сек.",
            this
        );
    }

    private void StopProtocol()
    {
        if (!isActive)
        {
            remainingSeconds = 0f;
            return;
        }

        isActive = false;
        remainingSeconds = 0f;
        ApplyDamageMultiplier(1f);

        Debug.Log(
            "[CoreEmergencyProtocol] Завершён. Урон турелей восстановлен.",
            this
        );
    }

    private void ApplyDamageMultiplier(float multiplier)
    {
        Turret[] turrets = FindObjectsByType<Turret>(
            FindObjectsSortMode.None
        );

        int count = 0;

        foreach (Turret turret in turrets)
        {
            if (turret == null)
                continue;

            turret.SetEmergencyDamageMultiplier(multiplier);
            count++;

            Debug.Log(
                $"[CoreEmergencyProtocol] {turret.name}: " +
                $"итоговый урон снаряда = {turret.CurrentProjectileDamage}.",
                turret
            );
        }

        Debug.Log(
            $"[CoreEmergencyProtocol] Множитель x{multiplier:0.00} " +
            $"применён к {count} турелям.",
            this
        );
    }

    private void OnDisable()
    {
        if (coreHealth != null)
            coreHealth.HealthChanged -= OnHealthChanged;

        if (gameFlowManager != null)
            gameFlowManager.PhaseChanged -= OnPhaseChanged;

        StopProtocol();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        criticalHealthRatio = Mathf.Clamp01(criticalHealthRatio);
        bonusDamagePercent = Mathf.Max(0f, bonusDamagePercent);
        durationSeconds = Mathf.Max(0.1f, durationSeconds);
    }
#endif
}
