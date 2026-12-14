
using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Turret))]
public sealed class TurretIndividualUpgrades :
    MonoBehaviour, IIndividualUpgradeTarget
{
    [Header("Upgrade Configuration")]
    [SerializeField]
    private TurretUpgradeDefinition upgradeDefinition;

    [Header("Runtime Levels")]
    [SerializeField] private int damageLevel;
    [SerializeField] private int fireRateLevel;
    [SerializeField] private int rangeLevel;

    private Turret turret;
    private GameFlowManager gameFlow;

    private int baseDamage;
    private float baseFireRate;
    private float baseRange;

    public TurretUpgradeDefinition Definition => upgradeDefinition;

    public int BaseDamage => baseDamage;
    public float BaseFireRate => baseFireRate;
    public float BaseRange => baseRange;

    public int CurrentDamage => turret != null ? turret.damage : 0;
    public float CurrentFireRate => turret != null ? turret.fireRate : 0f;
    public float CurrentRange => turret != null ? turret.range : 0f;

    public Transform UpgradeTransform => transform;

    public string UpgradeDisplayName =>
        upgradeDefinition != null
            ? upgradeDefinition.DisplayName
            : "Turret";

    public int UpgradeCount => 3;

    public event Action UpgradesChanged;

    private void Awake()
    {
        turret = GetComponent<Turret>();

        baseDamage = Mathf.Max(1, turret.damage);
        baseFireRate = Mathf.Max(0.01f, turret.fireRate);
        baseRange = Mathf.Max(0f, turret.range);

        damageLevel = 0;
        fireRateLevel = 0;
        rangeLevel = 0;

        ApplyUpgrades();
    }

    private void Start()
    {
        gameFlow = FindFirstObjectByType<GameFlowManager>();
    }

    public int GetLevel(TurretUpgradeStat stat)
    {
        switch (stat)
        {
            case TurretUpgradeStat.Damage:
                return damageLevel;

            case TurretUpgradeStat.FireRate:
                return fireRateLevel;

            case TurretUpgradeStat.Range:
                return rangeLevel;

            default:
                return 0;
        }
    }

    public int GetMaxLevel(TurretUpgradeStat stat)
    {
        return upgradeDefinition != null
            ? upgradeDefinition.GetMaxLevel(stat)
            : 0;
    }

    public float GetBonusPercent(TurretUpgradeStat stat)
    {
        if (upgradeDefinition == null)
            return 0f;

        return (
            upgradeDefinition.GetMultiplier(
                stat,
                GetLevel(stat)
            ) - 1f
        ) * 100f;
    }

    public bool TryGetNextPrice(
        TurretUpgradeStat stat,
        out int price)
    {
        price = 0;

        if (upgradeDefinition == null)
            return false;

        return upgradeDefinition.TryGetNextPrice(
            stat,
            GetLevel(stat),
            out price
        );
    }

    public bool CanPurchase(
        TurretUpgradeStat stat,
        out string reason)
    {
        reason = string.Empty;

        if (upgradeDefinition == null || turret == null)
        {
            reason = "Не настроены улучшения турели.";
            return false;
        }

        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (gameFlow == null ||
            gameFlow.CurrentPhase != GamePhase.Preparation)
        {
            reason = "Улучшения доступны только в подготовке.";
            return false;
        }

        if (Time.timeScale <= 0f)
        {
            reason = "Игра на паузе.";
            return false;
        }

        TurretHealth health = GetComponent<TurretHealth>();

        if (health == null ||
            health.IsDestroyed ||
            health.IsRepairing)
        {
            reason = "Турель недоступна для улучшения.";
            return false;
        }

        if (!TryGetNextPrice(stat, out int price))
        {
            reason = "Достигнут максимальный уровень.";
            return false;
        }

        ScrapResourceManager resources =
            ScrapResourceManager.Instance;

        if (resources == null)
        {
            reason = "Система Scrap не найдена.";
            return false;
        }

        if (!resources.CanAfford(price))
        {
            reason = "Недостаточно Scrap.";
            return false;
        }

        return true;
    }

    public bool TryPurchase(
        TurretUpgradeStat stat,
        out string message)
    {
        if (!CanPurchase(stat, out message))
            return false;

        if (!TryGetNextPrice(stat, out int price))
        {
            message = "Ошибка получения стоимости улучшения.";
            return false;
        }

        ScrapResourceManager resources =
            ScrapResourceManager.Instance;

        if (resources == null || !resources.TrySpend(price))
        {
            message = "Не удалось списать Scrap.";
            return false;
        }

        switch (stat)
        {
            case TurretUpgradeStat.Damage:
                damageLevel++;
                break;

            case TurretUpgradeStat.FireRate:
                fireRateLevel++;
                break;

            case TurretUpgradeStat.Range:
                rangeLevel++;
                break;
        }

        ApplyUpgrades();

        message =
            $"Улучшение приобретено. Уровень: {GetLevel(stat)}.";

        Debug.Log(
            $"[TurretIndividualUpgrades] '{name}': " +
            $"{stat}, уровень {GetLevel(stat)}, " +
            $"стоимость {price} Scrap.",
            this
        );

        UpgradesChanged?.Invoke();

        return true;
    }

    public string GetUpgradeTitle(int index)
    {
        switch (index)
        {
            case 0:
                return "УРОН";

            case 1:
                return "СКОРОСТРЕЛЬНОСТЬ";

            case 2:
                return "ДАЛЬНОСТЬ";

            default:
                return string.Empty;
        }
    }

    public string GetBonusText(int index)
    {
        if (index < 0 || index >= UpgradeCount)
            return string.Empty;

        TurretUpgradeStat stat = (TurretUpgradeStat)index;

        return $"+{GetBonusPercent(stat):0.#}%";
    }

    public string GetCurrentValueText(int index)
    {
        switch (index)
        {
            case 0:
                return $"{CurrentDamage} урона";

            case 1:
                return $"{CurrentFireRate:0.00} выстр./с";

            case 2:
                return $"Радиус атаки: {CurrentRange:0.#}";

            default:
                return string.Empty;
        }
    }

    public int GetLevel(int index)
    {
        if (index < 0 || index >= UpgradeCount)
            return 0;

        return GetLevel((TurretUpgradeStat)index);
    }

    public int GetMaxLevel(int index)
    {
        if (index < 0 || index >= UpgradeCount)
            return 0;

        return GetMaxLevel((TurretUpgradeStat)index);
    }

    public bool TryGetNextPrice(int index, out int price)
    {
        price = 0;

        if (index < 0 || index >= UpgradeCount)
            return false;

        return TryGetNextPrice(
            (TurretUpgradeStat)index,
            out price
        );
    }

    public bool CanPurchase(int index, out string reason)
    {
        if (index < 0 || index >= UpgradeCount)
        {
            reason = "Неизвестное улучшение.";
            return false;
        }

        return CanPurchase(
            (TurretUpgradeStat)index,
            out reason
        );
    }

    public bool TryPurchase(int index, out string message)
    {
        if (index < 0 || index >= UpgradeCount)
        {
            message = "Неизвестное улучшение.";
            return false;
        }

        return TryPurchase(
            (TurretUpgradeStat)index,
            out message
        );
    }

    private void ApplyUpgrades()
    {
        if (turret == null)
            return;

        if (upgradeDefinition == null)
        {
            turret.damage = baseDamage;
            turret.fireRate = baseFireRate;
            turret.range = baseRange;
            return;
        }

        float damageMultiplier =
            upgradeDefinition.GetMultiplier(
                TurretUpgradeStat.Damage,
                damageLevel
            );

        float fireRateMultiplier =
            upgradeDefinition.GetMultiplier(
                TurretUpgradeStat.FireRate,
                fireRateLevel
            );

        float rangeMultiplier =
            upgradeDefinition.GetMultiplier(
                TurretUpgradeStat.Range,
                rangeLevel
            );

        turret.damage = Mathf.Max(
            1,
            Mathf.RoundToInt(baseDamage * damageMultiplier)
        );

        turret.fireRate = Mathf.Max(
            0.01f,
            baseFireRate * fireRateMultiplier
        );

        turret.range = Mathf.Max(
            0f,
            baseRange * rangeMultiplier
        );
    }
}
