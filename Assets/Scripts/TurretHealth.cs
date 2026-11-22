
using System;
using System.Collections;
using UnityEngine;

public enum TurretCondition
{
    Functional, // Турель исправна
    Damaged,    // Турель повреждена
    Destroyed   // Турель уничтожена
}
[DisallowMultipleComponent]

public sealed class TurretHealth : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TurretData turretData;
    [SerializeField] private Turret turret;
    [SerializeField] private PlacedTurretFootprint footprint;

    [Header("Fallback Settings")]
    [SerializeField, Min(1f)]
    private float fallbackMaxDurability = 100f;

    [SerializeField, Range(0.05f, 0.95f)]
    private float fallbackDamagedThreshold = 0.5f;

    [SerializeField, Range(0.1f, 1f)]
    private float fallbackDamageMultiplier = 0.75f;

    [SerializeField, Range(0.1f, 1f)]
    private float fallbackFireRateMultiplier = 0.75f;

    [SerializeField, Min(0)]
    private int fallbackRepairCost = 40;

    [SerializeField, Min(0.1f)]
    private float fallbackRepairDuration = 5f;

    public float CurrentDurability => currentDurability;
    public float MaxDurability => maxDurability;

    public float Durability01 =>
        maxDurability > 0f
            ? currentDurability / maxDurability
            : 0f;

    public TurretCondition Condition => condition;

    public bool IsRepairing => isRepairing;

    public bool IsDestroyed =>
        condition == TurretCondition.Destroyed;

    public int CurrentRepairCost =>
        CalculateRepairCost();

    public event Action<TurretCondition, float, float>
        ConditionChanged;

    private float currentDurability;
    private float maxDurability;

    private float damagedThreshold;
    private float damagedDamageMultiplier;
    private float damagedFireRateMultiplier;

    private int repairCost;
    private float repairDuration;

    private TurretCondition condition =
        TurretCondition.Functional;

    private bool initialized;
    private bool isRepairing;

    private Coroutine repairRoutine;

    private Collider[] turretColliders;
    private bool[] originalColliderStates;

    /// <summary>
    /// Инициализация после установки турели.
    /// Вызывается BuildingManager.
    /// </summary>
    public void Initialize(
        TurretData data,
        Turret turretReference,
        PlacedTurretFootprint footprintReference)
    {
        turretData = data;
        turret = turretReference;
        footprint = footprintReference;

        ReadSettings();

        maxDurability = Mathf.Max(1f, maxDurability);
        currentDurability = maxDurability;

        CacheColliders();

        initialized = true;
        condition = TurretCondition.Functional;

        ApplyConditionEffects();

        if (turret != null)
            turret.SetHealthReference(this);

        NotifyConditionChanged();

        Debug.Log(
            $"[TurretHealth] Турель '{name}' создана. " +
            $"Прочность: {currentDurability}/{maxDurability}."
        );
    }

    private void Start()
    {
        // Запасная инициализация для турелей,
        // размещённых вручную в сцене.
        if (initialized)
            return;

        if (turret == null)
            turret = GetComponentInChildren<Turret>(true);

        if (footprint == null)
            footprint = GetComponent<PlacedTurretFootprint>();

        if (turretData == null && turret != null)
            turretData = turret.turretData;

        ReadSettings();

        maxDurability = Mathf.Max(1f, maxDurability);
        currentDurability = maxDurability;

        CacheColliders();

        initialized = true;
        condition = TurretCondition.Functional;

        ApplyConditionEffects();

        if (turret != null)
            turret.SetHealthReference(this);

        NotifyConditionChanged();
    }

    private void ReadSettings()
    {
        if (turretData != null)
        {
            maxDurability = turretData.maxDurability;

            damagedThreshold =
                turretData.damagedThreshold;

            damagedDamageMultiplier =
                turretData.damagedDamageMultiplier;

            damagedFireRateMultiplier =
                turretData.damagedFireRateMultiplier;

            repairCost = turretData.repairCost;
            repairDuration = turretData.repairDuration;
        }
        else
        {
            maxDurability = fallbackMaxDurability;

            damagedThreshold =
                fallbackDamagedThreshold;

            damagedDamageMultiplier =
                fallbackDamageMultiplier;

            damagedFireRateMultiplier =
                fallbackFireRateMultiplier;

            repairCost = fallbackRepairCost;
            repairDuration = fallbackRepairDuration;

            Debug.LogWarning(
                $"[TurretHealth] Для '{name}' не назначен " +
                "TurretData. Используются запасные настройки."
            );
        }
    }

    private void CacheColliders()
    {
        turretColliders =
            GetComponentsInChildren<Collider>(true);

        originalColliderStates =
            new bool[turretColliders.Length];

        for (int i = 0; i < turretColliders.Length; i++)
        {
            originalColliderStates[i] =
                turretColliders[i] != null &&
                turretColliders[i].enabled;
        }
    }

    private void SetCollidersEnabled(bool enabled)
    {
        if (turretColliders == null)
            return;

        for (int i = 0; i < turretColliders.Length; i++)
        {
            if (turretColliders[i] == null)
                continue;

            turretColliders[i].enabled =
                enabled && originalColliderStates[i];
        }
    }

    /// <summary>
    /// Наносит турели урон.
    /// Если турель ремонтировалась, получение урона прерывает ремонт.
    /// </summary>
    public void TakeDamage(float amount)
    {
        if (!initialized ||
            amount <= 0f ||
            IsDestroyed)
        {
            return;
        }

        bool repairWasInterrupted = false;

        if (isRepairing)
        {
            if (repairRoutine != null)
                StopCoroutine(repairRoutine);

            repairRoutine = null;
            isRepairing = false;

            repairWasInterrupted = true;

            Debug.LogWarning(
                $"[TurretHealth] Ремонт '{name}' прерван " +
                "из-за получения урона. Ресурсы не возвращены."
            );
        }

        currentDurability = Mathf.Max(
            0f,
            currentDurability - amount
        );

        UpdateCondition(repairWasInterrupted);

        Debug.Log(
            $"[TurretHealth] '{name}' получила {amount} урона. " +
            $"Прочность: {currentDurability:0.0}/" +
            $"{maxDurability:0.0}."
        );
    }

    /// <summary>
    /// Пересчитывает состояние по текущей прочности.
    /// </summary>
    private void UpdateCondition(bool forceApply = false)
    {
        TurretCondition newCondition;

        if (currentDurability <= 0f)
        {
            newCondition = TurretCondition.Destroyed;
        }
        else if (
            currentDurability <= maxDurability * damagedThreshold)
        {
            newCondition = TurretCondition.Damaged;
        }
        else
        {
            newCondition = TurretCondition.Functional;
        }

        bool changed = condition != newCondition;

        if (changed)
            condition = newCondition;

        if (changed || forceApply)
            ApplyConditionEffects();

        NotifyConditionChanged();
    }

    private void ApplyConditionEffects()
    {
        if (turret != null)
        {
            switch (condition)
            {
                case TurretCondition.Functional:
                    turret.SetPerformanceMultipliers(1f, 1f);
                    break;

                case TurretCondition.Damaged:
                    turret.SetPerformanceMultipliers(
                        damagedDamageMultiplier,
                        damagedFireRateMultiplier
                    );
                    break;

                case TurretCondition.Destroyed:
                    turret.SetPerformanceMultipliers(0f, 0f);
                    turret.SetOperational(false);
                    break;
            }
        }

        if (condition == TurretCondition.Destroyed)
        {
            SetCollidersEnabled(false);

            if (footprint != null)
                footprint.ReleaseOccupiedCells();

            return;
        }

        // Во время ремонта турель должна оставаться
        // отключённой, даже если её прочность уже выше нуля.
        if (isRepairing)
        {
            SetCollidersEnabled(false);

            if (turret != null)
                turret.SetOperational(false);

            return;
        }

        SetCollidersEnabled(true);

        if (turret != null)
            turret.SetOperational(true);
    }

    /// <summary>
    /// Возвращает стоимость ремонта с учётом недостающей прочности.
    /// </summary>
    private int CalculateRepairCost()
    {
        if (maxDurability <= 0f)
            return 0;

        float missingRatio =
            Mathf.Clamp01(
                (maxDurability - currentDurability) / maxDurability
            );

        return Mathf.CeilToInt(repairCost * missingRatio);
    }

    /// <summary>
    /// Проверяет, можно ли сейчас начать ремонт.
    /// Причина отказа передаётся интерфейсу.
    /// </summary>
    public bool CanStartRepair(out string reason)
    {
        reason = string.Empty;

        if (!initialized)
        {
            reason = "Турель ещё не инициализирована.";
            return false;
        }

        if (isRepairing)
        {
            reason = "Ремонт уже выполняется.";
            return false;
        }

        if (currentDurability >= maxDurability)
        {
            reason = "Турель исправна.";
            return false;
        }

        ScrapResourceManager resources =
            ScrapResourceManager.Instance;

        if (resources == null)
        {
            reason = "Менеджер ресурсов отсутствует.";
            return false;
        }

        bool needsReclaim =
            IsDestroyed && footprint != null;

        if (needsReclaim && !footprint.CanReclaimCells())
        {
            reason = "Место занято.";
            return false;
        }

        int cost = CalculateRepairCost();

        if (!resources.CanAfford(cost))
        {
            reason = "Недостаточно лома.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Запускает постепенный ремонт турели.
    /// </summary>
    public bool StartRepair()
    {
        if (!CanStartRepair(out string reason))
        {
            Debug.LogWarning(
                $"[TurretHealth] Невозможно начать ремонт '{name}': " +
                reason
            );

            return false;
        }

        ScrapResourceManager resources =
            ScrapResourceManager.Instance;

        int actualRepairCost = CalculateRepairCost();

        bool needsReclaim =
            IsDestroyed && footprint != null;

        if (!resources.TrySpend(actualRepairCost))
            return false;

        // Если турель уничтожена, возвращаем её клетки
        // в систему занятости перед началом ремонта.
        if (needsReclaim && !footprint.TryReclaimCells())
        {
            resources.AddScrap(actualRepairCost);

            Debug.LogWarning(
                $"[TurretHealth] Не удалось вернуть клетки '{name}'. " +
                "Стоимость ремонта возвращена."
            );

            return false;
        }

        isRepairing = true;

        if (turret != null)
            turret.SetOperational(false);

        SetCollidersEnabled(false);

        float missingRatio =
            Mathf.Clamp01(
                (maxDurability - currentDurability) / maxDurability
            );

        float duration = Mathf.Max(
            0.1f,
            repairDuration * missingRatio
        );

        NotifyConditionChanged();

        repairRoutine = StartCoroutine(
            RepairRoutine(duration)
        );

        Debug.Log(
            $"[TurretHealth] Начат ремонт '{name}'. " +
            $"Стоимость: {actualRepairCost}, " +
            $"время: {duration:0.0} сек."
        );

        return true;
    }

    private IEnumerator RepairRoutine(float duration)
    {
        float startDurability = currentDurability;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / duration);

            currentDurability = Mathf.Lerp(
                startDurability,
                maxDurability,
                progress
            );

            UpdateCondition();

            yield return null;
        }

        currentDurability = maxDurability;

        isRepairing = false;
        repairRoutine = null;

        // Принудительно применяем эффекты:
        // это важно, если состояние уже стало Functional
        // до последнего кадра ремонта.
        UpdateCondition(true);

        Debug.Log(
            $"[TurretHealth] Ремонт '{name}' завершён. " +
            $"Прочность: {currentDurability:0.0}/" +
            $"{maxDurability:0.0}."
        );
    }

    private void NotifyConditionChanged()
    {
        ConditionChanged?.Invoke(
            condition,
            currentDurability,
            maxDurability
        );
    }

    [ContextMenu("TEST: нанести 25 урона")]
    private void TestTakeDamage()
    {
        TakeDamage(25f);
    }

    [ContextMenu("TEST: начать ремонт")]
    private void TestStartRepair()
    {
        StartRepair();
    }
}
