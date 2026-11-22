
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewTurretData",
    menuName = "RedlineDefense/Turret Data"
)]
public class TurretData : ScriptableObject
{
    [Header("Info")]
    public string turretName = "Турель";
    public Sprite icon;
    [Min(0)] public int cost = 100;

    [Header("Placement")]
    [Min(1)]
    public Vector2Int footprintSize = Vector2Int.one;

    [Header("Prefabs")]
    public GameObject prefab;
    public GameObject previewPrefab;

    [Header("Durability")]
    [Min(1f)]
    public float maxDurability = 100f;

    [Range(0.05f, 0.95f)]
    [Tooltip("При достижении этой доли прочности турель считается повреждённой.")]
    public float damagedThreshold = 0.5f;

    [Range(0.1f, 1f)]
    [Tooltip("Множитель урона повреждённой турели.")]
    public float damagedDamageMultiplier = 0.75f;

    [Range(0.1f, 1f)]
    [Tooltip("Множитель скорострельности повреждённой турели.")]
    public float damagedFireRateMultiplier = 0.75f;

    [Header("Repair")]
    [Min(0)]
    [Tooltip("Базовая стоимость полного ремонта. При частичном повреждении цена пропорционально уменьшается.")]
    public int repairCost = 40;

    [Min(0.1f)]
    [Tooltip("Время полного ремонта в секундах.")]
    public float repairDuration = 5f;

#if UNITY_EDITOR
    private void OnValidate()
    {
        footprintSize.x = Mathf.Max(1, footprintSize.x);
        footprintSize.y = Mathf.Max(1, footprintSize.y);

        cost = Mathf.Max(0, cost);
        maxDurability = Mathf.Max(1f, maxDurability);

        damagedThreshold = Mathf.Clamp(
            damagedThreshold, 0.05f, 0.95f
        );

        damagedDamageMultiplier = Mathf.Clamp(
            damagedDamageMultiplier, 0.1f, 1f
        );

        damagedFireRateMultiplier = Mathf.Clamp(
            damagedFireRateMultiplier, 0.1f, 1f
        );

        repairCost = Mathf.Max(0, repairCost);
        repairDuration = Mathf.Max(0.1f, repairDuration);
    }
#endif
}
