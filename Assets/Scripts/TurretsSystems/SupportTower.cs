
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SupportTower : MonoBehaviour
{
    [Header("Cooling Aura")]
    [SerializeField, Min(0.5f)] private float supportRadius = 12f;
    [SerializeField, Min(0f)] private float coolingBonus = 0.5f;
    [SerializeField, Range(0f, 1f)] private float damagedPowerRatio = 0.5f;
    [SerializeField, Min(0.1f)] private float scanInterval = 0.4f;

    [Header("Visuals")]
    [SerializeField] private LineRenderer rangeRing;
    [SerializeField] private Light energyLight;
    [SerializeField] private Color operationalColor = new Color(0.1f, 0.9f, 1f);
    [SerializeField] private Color damagedColor = new Color(1f, 0.5f, 0.15f);

    [Header("World UI")]
    [SerializeField] private GameObject worldUiPrefab;
    [SerializeField] private Vector3 uiOffset = new Vector3(0f, 2.8f, 0f);

    private readonly HashSet<TurretOverheat> affectedTurrets =
        new HashSet<TurretOverheat>();

    private readonly HashSet<TurretOverheat> currentTargets =
        new HashSet<TurretOverheat>();

    private readonly List<TurretOverheat> removalBuffer =
        new List<TurretOverheat>();

    private TurretHealth health;
    private TurretData turretData;
    private GameFlowManager gameFlow;
    private GameObject uiInstance;
    private float scanTimer;

    public bool IsProvidingSupport =>
        isActiveAndEnabled &&
        health != null &&
        !health.IsDestroyed &&
        !health.IsRepairing &&
        gameFlow != null &&
        gameFlow.CurrentPhase == GamePhase.Combat;

    public float SupportRadius => supportRadius;
    public float CoolingBonus => coolingBonus;
    public int AffectedCount => affectedTurrets.Count;

    public void Initialize(TurretData data, TurretHealth healthReference)
    {
        turretData = data;
        health = healthReference;
    }

    public void ApplyUpgradedStats(float radius, float bonus)
    {
        supportRadius = Mathf.Max(0.5f, radius);
        coolingBonus = Mathf.Max(0f, bonus);

        BuildRangeRing();
        scanTimer = 0f;

        if (IsProvidingSupport)
            ScanForTurrets();
        else if (affectedTurrets.Count > 0)
            ClearAffectedTurrets();
    }

    private IEnumerator Start()
    {
        if (health == null)
            health = GetComponent<TurretHealth>();

        if (health == null)
        {
            Debug.LogError(
                "[SupportTower] Не найден TurretHealth. Постройка должна быть создана через BuildingManager.",
                this
            );
            enabled = false;
            yield break;
        }

        gameFlow = FindFirstObjectByType<GameFlowManager>();
        CreateWorldUi();
        BuildRangeRing();
        UpdateVisuals();

        yield return null;
        SetWorldUiName();

        scanTimer = 0f;
    }

    private void Update()
    {
        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        UpdateVisuals();

        if (!IsProvidingSupport)
        {
            if (affectedTurrets.Count > 0)
                ClearAffectedTurrets();

            return;
        }

        scanTimer -= Time.deltaTime;

        if (scanTimer > 0f)
            return;

        scanTimer = scanInterval;
        ScanForTurrets();
    }

    private void ScanForTurrets()
    {
        currentTargets.Clear();

        TurretOverheat[] turrets =
            FindObjectsByType<TurretOverheat>(FindObjectsSortMode.None);

        float radiusSqr = supportRadius * supportRadius;
        float bonus = coolingBonus;

        if (health.Condition == TurretCondition.Damaged)
            bonus *= damagedPowerRatio;

        foreach (TurretOverheat overheat in turrets)
        {
            if (overheat == null || !overheat.isActiveAndEnabled)
                continue;

            TurretHealth targetHealth = overheat.GetComponent<TurretHealth>();

            if (targetHealth != null &&
                (targetHealth.IsDestroyed || targetHealth.IsRepairing))
            {
                continue;
            }

            Vector3 offset = overheat.transform.position - transform.position;
            offset.y = 0f;

            if (offset.sqrMagnitude > radiusSqr)
                continue;

            currentTargets.Add(overheat);
            overheat.SetSupportCoolingBonus(this, bonus);
        }

        removalBuffer.Clear();

        foreach (TurretOverheat overheat in affectedTurrets)
        {
            if (overheat == null || !currentTargets.Contains(overheat))
                removalBuffer.Add(overheat);
        }

        foreach (TurretOverheat overheat in removalBuffer)
        {
            if (overheat != null)
                overheat.RemoveSupportCoolingBonus(this);
        }

        affectedTurrets.Clear();
        affectedTurrets.UnionWith(currentTargets);
    }

    private void ClearAffectedTurrets()
    {
        foreach (TurretOverheat overheat in affectedTurrets)
        {
            if (overheat != null)
                overheat.RemoveSupportCoolingBonus(this);
        }

        affectedTurrets.Clear();
        currentTargets.Clear();
        removalBuffer.Clear();
    }

    private void CreateWorldUi()
    {
        if (worldUiPrefab == null || uiInstance != null)
            return;

        uiInstance = Instantiate(
            worldUiPrefab,
            transform.position,
            Quaternion.identity
        );

        UIFollower follower = uiInstance.GetComponent<UIFollower>();

        if (follower != null)
        {
            follower.target = transform;
            follower.offset = uiOffset;
        }

        TurretUI view = uiInstance.GetComponent<TurretUI>();

        if (view != null)
            view.Initialize(health);
    }

    private void SetWorldUiName()
    {
        if (uiInstance == null)
            return;

        Transform nameTransform =
            uiInstance.transform.Find("HeaderPanel/TurretNameText");

        if (nameTransform == null)
            return;

        TMP_Text nameText =
            nameTransform.GetComponent<TMP_Text>();

        if (nameText != null)
        {
            string displayName = turretData != null
                ? turretData.turretName
                : "SUPPORT TOWER";

            nameText.text = displayName.ToUpperInvariant();
        }
    }

    private void BuildRangeRing()
    {
        if (rangeRing == null)
            return;

        const int segments = 72;

        rangeRing.useWorldSpace = false;
        rangeRing.loop = true;
        rangeRing.positionCount = segments;
        rangeRing.startWidth = 0.055f;
        rangeRing.endWidth = 0.055f;

        for (int i = 0; i < segments; i++)
        {
            float radians = 2f * Mathf.PI * i / segments;

            rangeRing.SetPosition(
                i,
                new Vector3(
                    Mathf.Cos(radians) * supportRadius,
                    0f,
                    Mathf.Sin(radians) * supportRadius
                )
            );
        }
    }

    private void UpdateVisuals()
    {
        bool damaged = health != null &&
                       health.Condition == TurretCondition.Damaged;

        if (rangeRing != null)
            rangeRing.enabled = IsProvidingSupport;

        if (energyLight != null)
        {
            energyLight.enabled = IsProvidingSupport;
            energyLight.color = damaged ? damagedColor : operationalColor;
        }
    }

    [ContextMenu("DEBUG/Print Support Status")]
    private void DebugPrintStatus()
    {
        Debug.Log(
            $"[SupportTower] '{name}': active={IsProvidingSupport}, " +
            $"radius={supportRadius:0.#}, targets={AffectedCount}, " +
            $"bonus={coolingBonus * 100f:0.#}%",
            this
        );
    }

    private void OnDisable()
    {
        ClearAffectedTurrets();

        if (rangeRing != null)
            rangeRing.enabled = false;

        if (energyLight != null)
            energyLight.enabled = false;
    }

    private void OnDestroy()
    {
        ClearAffectedTurrets();

        if (uiInstance != null)
            Destroy(uiInstance);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.1f, 0.8f, 0.95f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, supportRadius);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        supportRadius = Mathf.Max(0.5f, supportRadius);
        coolingBonus = Mathf.Max(0f, coolingBonus);
        damagedPowerRatio = Mathf.Clamp01(damagedPowerRatio);
        scanInterval = Mathf.Max(0.1f, scanInterval);
    }
#endif
}
