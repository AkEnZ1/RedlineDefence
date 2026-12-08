
using UnityEngine;

public enum TurretUpgradeStat
{
    Damage,
    FireRate,
    Range
}

[CreateAssetMenu(
    fileName = "NewTurretUpgrades",
    menuName = "Redline Defence/Upgrades/Turret Upgrade Definition"
)]
public sealed class TurretUpgradeDefinition : ScriptableObject
{
    [Header("Info")]
    [SerializeField] private string displayName = "Laser Gun - Sniper";

    [Header("Damage")]
    [SerializeField, Min(0f)]
    private float damageBonusPerLevel = 0.15f;

    [SerializeField]
    private int[] damagePrices = { 60, 110, 170 };

    [Header("Fire Rate")]
    [SerializeField, Min(0f)]
    private float fireRateBonusPerLevel = 0.08f;

    [SerializeField]
    private int[] fireRatePrices = { 70, 130, 190 };

    [Header("Range")]
    [SerializeField, Min(0f)]
    private float rangeBonusPerLevel = 0.10f;

    [SerializeField]
    private int[] rangePrices = { 50, 90, 140 };

    public string DisplayName => displayName;

    public int GetMaxLevel(TurretUpgradeStat stat)
    {
        int[] prices = GetPrices(stat);
        return prices != null ? prices.Length : 0;
    }

    public float GetBonusPerLevel(TurretUpgradeStat stat)
    {
        switch (stat)
        {
            case TurretUpgradeStat.Damage:
                return damageBonusPerLevel;

            case TurretUpgradeStat.FireRate:
                return fireRateBonusPerLevel;

            case TurretUpgradeStat.Range:
                return rangeBonusPerLevel;

            default:
                return 0f;
        }
    }

    public float GetMultiplier(TurretUpgradeStat stat, int level)
    {
        int safeLevel = Mathf.Clamp(
            level,
            0,
            GetMaxLevel(stat)
        );

        return 1f + GetBonusPerLevel(stat) * safeLevel;
    }

    public bool TryGetNextPrice(
        TurretUpgradeStat stat,
        int currentLevel,
        out int price)
    {
        price = 0;

        int[] prices = GetPrices(stat);

        if (prices == null ||
            currentLevel < 0 ||
            currentLevel >= prices.Length)
        {
            return false;
        }

        price = Mathf.Max(0, prices[currentLevel]);
        return true;
    }

    private int[] GetPrices(TurretUpgradeStat stat)
    {
        switch (stat)
        {
            case TurretUpgradeStat.Damage:
                return damagePrices;

            case TurretUpgradeStat.FireRate:
                return fireRatePrices;

            case TurretUpgradeStat.Range:
                return rangePrices;

            default:
                return null;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        damageBonusPerLevel = Mathf.Max(0f, damageBonusPerLevel);
        fireRateBonusPerLevel = Mathf.Max(0f, fireRateBonusPerLevel);
        rangeBonusPerLevel = Mathf.Max(0f, rangeBonusPerLevel);

        ValidatePrices(damagePrices);
        ValidatePrices(fireRatePrices);
        ValidatePrices(rangePrices);
    }

    private static void ValidatePrices(int[] prices)
    {
        if (prices == null)
            return;

        for (int i = 0; i < prices.Length; i++)
            prices[i] = Mathf.Max(0, prices[i]);
    }
#endif
}
