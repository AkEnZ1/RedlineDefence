using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Turret))]
public sealed class TurretOverheat : MonoBehaviour
{
    [Header("Heat Settings")]
    [SerializeField, Min(1f)] private float maxHeat = 100f;
    [SerializeField, Min(0f)] private float heatPerShot = 20f;
    [SerializeField, Min(0f)] private float coolingPerSecond = 12f;
    [SerializeField, Range(0f, 0.99f)] private float resumeHeatRatio = 0.35f;

    [Header("Runtime State")]
    [SerializeField] private float currentHeat;
    [SerializeField] private bool isOverheated;
    [SerializeField] private float currentCoolingMultiplier = 1f;

    private readonly Dictionary<SupportTower, float> coolingBonuses =
        new Dictionary<SupportTower, float>();

    private GameFlowManager gameFlow;

    public float CurrentHeat => currentHeat;
    public float MaxHeat => maxHeat;
    public float Heat01 => Mathf.Clamp01(currentHeat / maxHeat);
    public bool IsOverheated => isOverheated;
    public bool CanFire => !isOverheated;
    public float CoolingMultiplier => currentCoolingMultiplier;
    public float EffectiveCoolingPerSecond =>
        coolingPerSecond * currentCoolingMultiplier;

    public event Action<float, bool> HeatChanged;

    private void Awake()
    {
        ResetHeat();
    }

    private void OnEnable()
    {
        ConnectGameFlow();
    }

    private void Start()
    {
        ConnectGameFlow();
    }

    private void Update()
    {
        if (gameFlow == null)
            ConnectGameFlow();

        currentCoolingMultiplier = CalculateCoolingMultiplier();

        if (gameFlow == null ||
            gameFlow.CurrentPhase != GamePhase.Combat ||
            currentHeat <= 0f)
        {
            return;
        }

        float newHeat = Mathf.Max(
            0f,
            currentHeat - EffectiveCoolingPerSecond * Time.deltaTime
        );

        if (Mathf.Approximately(newHeat, currentHeat))
            return;

        currentHeat = newHeat;

        if (isOverheated && currentHeat <= maxHeat * resumeHeatRatio)
        {
            isOverheated = false;

            Debug.Log(
                $"[TurretOverheat] '{name}' остыла до " +
                $"{currentHeat:0.#}/{maxHeat:0.#}. Стрельба разрешена.",
                this
            );
        }

        NotifyHeatChanged();
    }

    public void RegisterShot()
    {
        if (!enabled || isOverheated || heatPerShot <= 0f)
            return;

        if (gameFlow == null || gameFlow.CurrentPhase != GamePhase.Combat)
            return;

        currentHeat = Mathf.Min(maxHeat, currentHeat + heatPerShot);

        if (currentHeat >= maxHeat)
        {
            isOverheated = true;

            Debug.LogWarning(
                $"[TurretOverheat] '{name}' перегрелась! " +
                "Стрельба заблокирована до охлаждения.",
                this
            );
        }

        NotifyHeatChanged();
    }

    public void SetSupportCoolingBonus(SupportTower source, float bonus)
    {
        if (source == null)
            return;

        coolingBonuses[source] = Mathf.Max(0f, bonus);
        currentCoolingMultiplier = CalculateCoolingMultiplier();
    }

    public void RemoveSupportCoolingBonus(SupportTower source)
    {
        if (source == null)
            return;

        coolingBonuses.Remove(source);
        currentCoolingMultiplier = CalculateCoolingMultiplier();
    }

    private float CalculateCoolingMultiplier()
    {
        float strongestBonus = 0f;

        foreach (KeyValuePair<SupportTower, float> entry in coolingBonuses)
        {
            if (entry.Key != null && entry.Key.IsProvidingSupport)
                strongestBonus = Mathf.Max(strongestBonus, entry.Value);
        }

        return 1f + strongestBonus;
    }

    public void ResetHeat()
    {
        currentHeat = 0f;
        isOverheated = false;
        NotifyHeatChanged();
    }

    [ContextMenu("DEBUG/Force Overheat")]
    private void DebugForceOverheat()
    {
        if (!Application.isPlaying)
            return;

        currentHeat = maxHeat;
        isOverheated = true;
        NotifyHeatChanged();
    }

    [ContextMenu("DEBUG/Reset Heat")]
    private void DebugResetHeat()
    {
        if (Application.isPlaying)
            ResetHeat();
    }

    private void ConnectGameFlow()
    {
        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (gameFlow == null)
            return;

        gameFlow.PhaseChanged -= OnPhaseChanged;
        gameFlow.PhaseChanged += OnPhaseChanged;

        if (gameFlow.CurrentPhase == GamePhase.Preparation)
            ResetHeat();
    }

    private void OnPhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Preparation)
            ResetHeat();
    }

    private void NotifyHeatChanged()
    {
        HeatChanged?.Invoke(Heat01, isOverheated);
    }

    private void OnDisable()
    {
        if (gameFlow != null)
            gameFlow.PhaseChanged -= OnPhaseChanged;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        maxHeat = Mathf.Max(1f, maxHeat);
        heatPerShot = Mathf.Max(0f, heatPerShot);
        coolingPerSecond = Mathf.Max(0f, coolingPerSecond);
        resumeHeatRatio = Mathf.Clamp(resumeHeatRatio, 0f, 0.99f);
        currentHeat = Mathf.Clamp(currentHeat, 0f, maxHeat);
    }
#endif
}
