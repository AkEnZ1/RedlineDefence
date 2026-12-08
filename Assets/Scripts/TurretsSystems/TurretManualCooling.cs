
using UnityEngine;

public enum TurretCoolingAvailability
{
    Ready,
    NotInCombat,
    GamePaused,
    TurretUnavailable,
    CoolingDown,
    TemperatureTooLow,
    InsufficientScrap,
    MissingResources
}

[DisallowMultipleComponent]
[RequireComponent(typeof(TurretOverheat))]
public sealed class TurretManualCooling : MonoBehaviour
{
    [Header("Manual Cooling Settings")]
    [SerializeField, Min(0)]
    private int scrapCost = 25;

    [SerializeField, Range(0f, 1f)]
    private float minimumHeatRatio = 0.4f;

    [SerializeField, Min(0f)]
    private float cooldownDuration = 20f;

    [Header("Runtime State")]
    [SerializeField]
    private float remainingCooldown;

    private TurretOverheat overheat;
    private Turret turret;
    private TurretHealth turretHealth;
    private GameFlowManager gameFlow;

    public int ScrapCost => scrapCost;
    public float MinimumHeatPercent => minimumHeatRatio * 100f;
    public float CooldownDuration => cooldownDuration;
    public float RemainingCooldown => remainingCooldown;

    public bool CanCool =>
        GetAvailability() == TurretCoolingAvailability.Ready;

    private void Awake()
    {
        overheat = GetComponent<TurretOverheat>();
        turret = GetComponent<Turret>();
        turretHealth = GetComponent<TurretHealth>();

        remainingCooldown = 0f;
    }

    private void Start()
    {
        gameFlow = FindFirstObjectByType<GameFlowManager>();
    }

    private void Update()
    {
        if (gameFlow == null)
        {
            gameFlow = FindFirstObjectByType<GameFlowManager>();
        }

        if (gameFlow == null)
            return;

        if (gameFlow.CurrentPhase == GamePhase.Preparation)
        {
            remainingCooldown = 0f;
            return;
        }

        if (gameFlow.CurrentPhase != GamePhase.Combat)
            return;

        if (remainingCooldown > 0f)
        {
            remainingCooldown = Mathf.Max(
                0f,
                remainingCooldown - Time.deltaTime
            );
        }
    }

    public TurretCoolingAvailability GetAvailability()
    {
        if (!isActiveAndEnabled)
            return TurretCoolingAvailability.TurretUnavailable;

        if (gameFlow == null)
        {
            gameFlow = FindFirstObjectByType<GameFlowManager>();
        }

        if (gameFlow == null ||
            gameFlow.CurrentPhase != GamePhase.Combat)
        {
            return TurretCoolingAvailability.NotInCombat;
        }

        if (Time.timeScale <= 0f)
            return TurretCoolingAvailability.GamePaused;

        if (overheat == null)
            overheat = GetComponent<TurretOverheat>();

        if (turret == null)
            turret = GetComponent<Turret>();

        if (turretHealth == null)
            turretHealth = GetComponent<TurretHealth>();

        if (overheat == null ||
            !overheat.isActiveAndEnabled ||
            turret == null ||
            turretHealth == null ||
            !turret.IsOperational ||
            turretHealth.IsRepairing ||
            turretHealth.IsDestroyed)
        {
            return TurretCoolingAvailability.TurretUnavailable;
        }

        if (remainingCooldown > 0f)
            return TurretCoolingAvailability.CoolingDown;

        if (!overheat.IsOverheated &&
            overheat.Heat01 < minimumHeatRatio)
        {
            return TurretCoolingAvailability.TemperatureTooLow;
        }

        ScrapResourceManager resources =
            ScrapResourceManager.Instance;

        if (resources == null)
            return TurretCoolingAvailability.MissingResources;

        if (!resources.CanAfford(scrapCost))
        {
            return TurretCoolingAvailability.InsufficientScrap;
        }

        return TurretCoolingAvailability.Ready;
    }

    public bool TryCool()
    {
        if (GetAvailability() != TurretCoolingAvailability.Ready)
            return false;

        ScrapResourceManager resources =
            ScrapResourceManager.Instance;

        if (resources == null || !resources.TrySpend(scrapCost))
            return false;

        overheat.ResetHeat();
        remainingCooldown = cooldownDuration;

        Debug.Log(
            $"[TurretManualCooling] '{name}' охлаждена. " +
            $"Стоимость: {scrapCost} Scrap. " +
            $"Температура: {overheat.CurrentHeat:0.#}/" +
            $"{overheat.MaxHeat:0.#}. " +
            $"Перезарядка: {cooldownDuration:0.#} сек.",
            this
        );

        return true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        scrapCost = Mathf.Max(0, scrapCost);
        minimumHeatRatio = Mathf.Clamp01(minimumHeatRatio);
        cooldownDuration = Mathf.Max(0f, cooldownDuration);
        remainingCooldown = Mathf.Max(0f, remainingCooldown);
    }
#endif
}
