
using UnityEngine;

[CreateAssetMenu(
    fileName = "SupportTowerUpgrades",
    menuName = "Redline Defence/Upgrades/Support Tower Upgrade Definition"
)]
public sealed class SupportTowerUpgradeDefinition : ScriptableObject
{
    [Header("Information")]
    [SerializeField]
    private string displayName =
        "Support Tower - Cooling Relay";

    [Header("Support Radius")]
    [SerializeField, Min(0f)]
    private float radiusIncreasePerLevel = 2f;

    [SerializeField]
    private int[] radiusPrices = { 40, 70, 110 };

    [Header("Cooling Efficiency")]
    [SerializeField, Min(0f)]
    private float coolingIncreasePerLevel = 0.15f;

    [SerializeField]
    private int[] coolingPrices = { 60, 100, 150 };

    public string DisplayName => displayName;

    public float RadiusIncreasePerLevel =>
        radiusIncreasePerLevel;

    public float CoolingIncreasePerLevel =>
        coolingIncreasePerLevel;

    public int GetMaxLevel(int index)
    {
        int[] prices = GetPrices(index);
        return prices != null ? prices.Length : 0;
    }

    public bool TryGetNextPrice(
        int index,
        int currentLevel,
        out int price)
    {
        price = 0;

        int[] prices = GetPrices(index);

        if (prices == null ||
            currentLevel < 0 ||
            currentLevel >= prices.Length)
        {
            return false;
        }

        price = prices[currentLevel];
        return true;
    }

    private int[] GetPrices(int index)
    {
        switch (index)
        {
            case 0:
                return radiusPrices;

            case 1:
                return coolingPrices;

            default:
                return null;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        radiusIncreasePerLevel =
            Mathf.Max(0f, radiusIncreasePerLevel);

        coolingIncreasePerLevel =
            Mathf.Max(0f, coolingIncreasePerLevel);

        ValidatePrices(radiusPrices);
        ValidatePrices(coolingPrices);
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
