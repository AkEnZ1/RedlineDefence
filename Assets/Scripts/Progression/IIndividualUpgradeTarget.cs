
using UnityEngine;

public interface IIndividualUpgradeTarget
{
    Transform UpgradeTransform { get; }
    string UpgradeDisplayName { get; }
    int UpgradeCount { get; }

    string GetUpgradeTitle(int index);
    string GetBonusText(int index);
    string GetCurrentValueText(int index);

    int GetLevel(int index);
    int GetMaxLevel(int index);

    bool TryGetNextPrice(int index, out int price);
    bool CanPurchase(int index, out string reason);
    bool TryPurchase(int index, out string message);
}
