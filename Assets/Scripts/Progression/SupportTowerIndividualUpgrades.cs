
using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SupportTower))]
public sealed class SupportTowerIndividualUpgrades :
    MonoBehaviour, IIndividualUpgradeTarget
{
    [Header("Upgrade Configuration")]
    [SerializeField]
    private SupportTowerUpgradeDefinition upgradeDefinition;

    [Header("Runtime Levels")]
    [SerializeField] private int radiusLevel;
    [SerializeField] private int coolingLevel;

    private SupportTower supportTower;
    private GameFlowManager gameFlow;

    private float baseRadius;
    private float baseCoolingBonus;

    public Transform UpgradeTransform => transform;

    public string UpgradeDisplayName =>
        upgradeDefinition != null
            ? upgradeDefinition.DisplayName
            : "Support Tower";

    public int UpgradeCount => 2;

    public float CurrentRadius =>
        supportTower != null ? supportTower.SupportRadius : 0f;

    public float CurrentCoolingBonus =>
        supportTower != null ? supportTower.CoolingBonus : 0f;

    public event Action UpgradesChanged;

    private void Awake()
    {
        supportTower = GetComponent<SupportTower>();

        baseRadius = supportTower.SupportRadius;
        baseCoolingBonus = supportTower.CoolingBonus;

        radiusLevel = 0;
        coolingLevel = 0;

        ApplyUpgrades();
    }

    private void Start()
    {
        gameFlow = FindFirstObjectByType<GameFlowManager>();
    }

    public string GetUpgradeTitle(int index)
    {
        switch (index)
        {
            case 0:
                return "РАДИУС ПОДДЕРЖКИ";

            case 1:
                return "ЭФФЕКТИВНОСТЬ ОХЛАЖДЕНИЯ";

            default:
                return string.Empty;
        }
    }

    public string GetBonusText(int index)
    {
        if (upgradeDefinition == null)
            return string.Empty;

        switch (index)
        {
            case 0:
                float addedRadius =
                    upgradeDefinition.RadiusIncreasePerLevel *
                    radiusLevel;

                return $"+{addedRadius:0.#} ед.";

            case 1:
                float addedCooling =
                    upgradeDefinition.CoolingIncreasePerLevel *
                    coolingLevel * 100f;

                return $"+{addedCooling:0.#} п.п.";

            default:
                return string.Empty;
        }
    }

    public string GetCurrentValueText(int index)
    {
        switch (index)
        {
            case 0:
                return $"Радиус: {CurrentRadius:0.#} ед.";

            case 1:
                return
                    $"Бонус охлаждения: +{CurrentCoolingBonus * 100f:0.#}%";

            default:
                return string.Empty;
        }
    }

    public int GetLevel(int index)
    {
        switch (index)
        {
            case 0:
                return radiusLevel;

            case 1:
                return coolingLevel;

            default:
                return 0;
        }
    }

    public int GetMaxLevel(int index)
    {
        return upgradeDefinition != null
            ? upgradeDefinition.GetMaxLevel(index)
            : 0;
    }

    public bool TryGetNextPrice(int index, out int price)
    {
        price = 0;

        if (upgradeDefinition == null)
            return false;

        return upgradeDefinition.TryGetNextPrice(
            index,
            GetLevel(index),
            out price
        );
    }

    public bool CanPurchase(int index, out string reason)
    {
        reason = string.Empty;

        if (!isActiveAndEnabled ||
            upgradeDefinition == null ||
            supportTower == null ||
            index < 0 ||
            index >= UpgradeCount)
        {
            reason = "Улучшения башни не настроены.";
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
            reason = "Башня недоступна для улучшения.";
            return false;
        }

        if (!TryGetNextPrice(index, out int price))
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

    public bool TryPurchase(int index, out string message)
    {
        if (!CanPurchase(index, out message))
            return false;

        if (!TryGetNextPrice(index, out int price))
        {
            message = "Не удалось определить стоимость.";
            return false;
        }

        ScrapResourceManager resources =
            ScrapResourceManager.Instance;

        if (resources == null || !resources.TrySpend(price))
        {
            message = "Не удалось списать Scrap.";
            return false;
        }

        if (index == 0)
            radiusLevel++;
        else if (index == 1)
            coolingLevel++;

        ApplyUpgrades();

        message =
            $"{GetUpgradeTitle(index)}: уровень {GetLevel(index)}.";

        Debug.Log(
            $"[SupportTowerIndividualUpgrades] '{name}': " +
            $"{GetUpgradeTitle(index)}, " +
            $"уровень {GetLevel(index)}, " +
            $"стоимость {price} Scrap, " +
            $"радиус {CurrentRadius:0.#}, " +
            $"охлаждение +{CurrentCoolingBonus * 100f:0.#}%.",
            this
        );

        UpgradesChanged?.Invoke();
        return true;
    }

    private void ApplyUpgrades()
    {
        if (supportTower == null)
            return;

        if (upgradeDefinition == null)
        {
            supportTower.ApplyUpgradedStats(
                baseRadius,
                baseCoolingBonus
            );

            return;
        }

        float radius =
            baseRadius +
            radiusLevel * upgradeDefinition.RadiusIncreasePerLevel;

        float cooling =
            baseCoolingBonus +
            coolingLevel * upgradeDefinition.CoolingIncreasePerLevel;

        supportTower.ApplyUpgradedStats(radius, cooling);
    }
}
