
using UnityEngine;

public class Turret : MonoBehaviour
{
    [Header("Данные турели (ScriptableObject)")]
    public TurretData turretData;

    [Header("Настройки характеристик")]
    [Min(0f)] public float range = 5f;
    [Min(0.01f)] public float fireRate = 1f;
    [Min(1)] public int damage = 20;
    [Min(0.01f)] public float projectileSpeed = 10f;

    [Header("Ссылки на объекты")]
    public Transform partToRotate;
    public GameObject projectilePrefab;
    public Transform[] firePoints;

    [Header("Способности")]
    public float abilityDuration = 5f;
    public float freezeCooldown = 10f;
    public float fireCooldown = 12f;
    public float poisonCooldown = 15f;

    [Header("Интерфейс турели")]
    public TurretUI turretUI;
    public GameObject uiPrefab;
    public Vector3 uiOffset = new Vector3(0, 2f, 0);

    private Transform target;

    private float fireCountdown;
    private int currentFirePointIndex;

    private AbilityType currentAbility = AbilityType.None;

    private float abilityTimer;
    private float freezeTimer;
    private float fireTimer;
    private float poisonTimer;

    private Color normalColor = Color.white;
    private Color freezeColor = Color.cyan;
    private Color fireColor = Color.red;
    private Color poisonColor = Color.green;

    private GameObject myUIInstance;

    private TurretHealth turretHealth;
    private GameFlowManager gameFlow;
    private TurretOverheat turretOverheat;

    private bool isOperational = true;
    private bool hasStarted;

    private float damageMultiplier = 1f;
    private float fireRateMultiplier = 1f;
    private float emergencyDamageMultiplier = 1f;

    public bool IsOperational => isOperational;
    public float EmergencyDamageMultiplier => emergencyDamageMultiplier;

    public int CurrentProjectileDamage => Mathf.Max(
        1,
        Mathf.RoundToInt(
            damage * damageMultiplier * emergencyDamageMultiplier
        )
    );

    private void Start()
    {
        hasStarted = true;
        gameFlow = FindFirstObjectByType<GameFlowManager>();
        turretOverheat = GetComponent<TurretOverheat>();

        CreateTurretUI();
        RefreshAbilityButtonStates();

        if (isOperational)
            StartTargetSearch();
    }

    private void Update()
    {
        RefreshAbilityButtonStates();

        if (!isOperational)
            return;

        UpdateAbilityTimers();
        UpdateUIFollower();

        fireCountdown -= Time.deltaTime;

        if (target == null)
            return;

        LockOnTarget();

        if (fireCountdown <= 0f)
        {
            if (turretOverheat != null && !turretOverheat.CanFire)
                return;

            if (!Shoot())
                return;

            if (turretOverheat != null)
                turretOverheat.RegisterShot();

            float effectiveFireRate =
                Mathf.Max(0.01f, fireRate * fireRateMultiplier);

            fireCountdown = 1f / effectiveFireRate;
        }
    }

    /// <summary>
    /// Передаёт ссылку на систему прочности.
    /// </summary>
    public void SetHealthReference(TurretHealth health)
    {
        turretHealth = health;

        // Если UI уже создан, сразу связываем его с прочностью.
        if (turretUI != null)
            turretUI.Initialize(turretHealth);
    }

    /// <summary>
    /// Изменяет эффективность турели.
    /// Вызывается TurretHealth.
    /// </summary>
    public void SetPerformanceMultipliers(
        float newDamageMultiplier,
        float newFireRateMultiplier)
    {
        damageMultiplier = Mathf.Clamp(
            newDamageMultiplier, 0f, 1f
        );

        fireRateMultiplier = Mathf.Clamp(
            newFireRateMultiplier, 0f, 1f
        );
    }

    public void SetEmergencyDamageMultiplier(float multiplier)
    {
        emergencyDamageMultiplier = Mathf.Max(0f, multiplier);
    }

    [ContextMenu("DEBUG/Print Current Projectile Damage")]
    private void DebugPrintCurrentProjectileDamage()
    {
        Debug.Log(
            $"[Turret] {name}: базовый урон = {damage}, " +
            $"множитель прочности = {damageMultiplier:0.00}, " +
            $"аварийный множитель = {emergencyDamageMultiplier:0.00}, " +
            $"итоговый урон снаряда = {CurrentProjectileDamage}.",
            this
        );
    }

    /// <summary>
    /// Включает или отключает боевые функции турели.
    /// </summary>
    public void SetOperational(bool value)
    {
        if (isOperational == value)
            return;

        isOperational = value;
        target = null;
        RefreshAbilityButtonStates();

        if (!hasStarted)
            return;

        CancelInvoke(nameof(UpdateTarget));

        if (isOperational)
            StartTargetSearch();
    }

    private void StartTargetSearch()
    {
        if (!isOperational)
            return;

        CancelInvoke(nameof(UpdateTarget));

        UpdateTarget();

        InvokeRepeating(
            nameof(UpdateTarget),
            0.5f,
            0.5f
        );
    }

    private void CreateTurretUI()
    {
        if (uiPrefab != null && myUIInstance == null)
        {
            myUIInstance = Instantiate(
                uiPrefab,
                transform.position,
                transform.rotation
            );

            UIFollower follower =
                myUIInstance.GetComponent<UIFollower>();

            if (follower != null)
            {
                follower.target = transform;
                follower.offset = uiOffset;
            }

            TurretUI uiScript =
                myUIInstance.GetComponent<TurretUI>();

            if (uiScript != null)
                turretUI = uiScript;
        }

        // Связываем интерфейс с прочностью.
        // Этот вызов работает и для UI, уже находящегося в сцене.
        if (turretUI != null)
            turretUI.Initialize(turretHealth);

        AddAbilityButtonListeners();
        RefreshAbilityButtonStates();
    }

    private void AddAbilityButtonListeners()
    {
        if (turretUI == null)
            return;

        if (turretUI.freezeButton != null)
        {
            turretUI.freezeButton.onClick.RemoveListener(
                ActivateFreeze
            );

            turretUI.freezeButton.onClick.AddListener(
                ActivateFreeze
            );
        }

        if (turretUI.fireButton != null)
        {
            turretUI.fireButton.onClick.RemoveListener(
                ActivateFire
            );

            turretUI.fireButton.onClick.AddListener(
                ActivateFire
            );
        }

        if (turretUI.poisonButton != null)
        {
            turretUI.poisonButton.onClick.RemoveListener(
                ActivatePoison
            );

            turretUI.poisonButton.onClick.AddListener(
                ActivatePoison
            );
        }
    }

    private void UpdateUIFollower()
    {
        if (myUIInstance == null)
            return;

        UIFollower follower =
            myUIInstance.GetComponent<UIFollower>();

        if (follower != null)
            follower.offset = uiOffset;
    }

    private void UpdateTarget()
    {
        if (!isOperational)
            return;

        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        float shortestDistance = Mathf.Infinity;
        Transform nearestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null)
                continue;

            float distanceToEnemy = Vector3.Distance(
                transform.position,
                enemy.transform.position
            );

            if (distanceToEnemy < shortestDistance)
            {
                shortestDistance = distanceToEnemy;
                nearestEnemy = enemy.transform;
            }
        }

        if (nearestEnemy != null &&
            shortestDistance <= range)
        {
            target = nearestEnemy;
        }
        else
        {
            target = null;
        }
    }

    private void LockOnTarget()
    {
        if (target == null || partToRotate == null)
            return;

        Vector3 direction =
            target.position - transform.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion lookRotation =
            Quaternion.LookRotation(-direction);

        Vector3 rotation = Quaternion.Lerp(
            partToRotate.rotation,
            lookRotation,
            Time.deltaTime * 10f
        ).eulerAngles;

        partToRotate.rotation = Quaternion.Euler(
            rotation.x,
            rotation.y,
            0f
        );
    }

    private bool Shoot()
    {
        if (target == null ||
            projectilePrefab == null ||
            firePoints == null ||
            firePoints.Length == 0)
        {
            return false;
        }

        if (currentFirePointIndex >= firePoints.Length)
            currentFirePointIndex = 0;

        Transform firePoint =
            firePoints[currentFirePointIndex];

        if (firePoint == null)
        {
            currentFirePointIndex =
                (currentFirePointIndex + 1) % firePoints.Length;

            return false;
        }

        GameObject projectileGO = Instantiate(
            projectilePrefab,
            firePoint.position,
            firePoint.rotation
        );

        Projectile projectile =
            projectileGO.GetComponent<Projectile>();

        if (projectile == null)
        {
            Debug.LogWarning(
                "[Turret] На Prefab снаряда отсутствует Projectile."
            );

            Destroy(projectileGO);
            return false;
        }

        Color projectileColor = normalColor;

        if (currentAbility == AbilityType.Freeze)
            projectileColor = freezeColor;
        else if (currentAbility == AbilityType.Fire)
            projectileColor = fireColor;
        else if (currentAbility == AbilityType.Poison)
            projectileColor = poisonColor;

        int effectiveDamage = CurrentProjectileDamage;

        projectile.Seek(
            target,
            projectileSpeed,
            effectiveDamage,
            currentAbility,
            projectileColor
        );

        currentFirePointIndex =
            (currentFirePointIndex + 1) % firePoints.Length;

        return true;
    }

    private void UpdateAbilityTimers()
    {
        if (currentAbility != AbilityType.None)
        {
            abilityTimer -= Time.deltaTime;

            if (abilityTimer <= 0f)
            {
                abilityTimer = 0f;
                currentAbility = AbilityType.None;
            }
        }

        if (freezeTimer > 0f)
            freezeTimer -= Time.deltaTime;

        if (fireTimer > 0f)
            fireTimer -= Time.deltaTime;

        if (poisonTimer > 0f)
            poisonTimer -= Time.deltaTime;

        UpdateAbilitySliders();
    }

    private void UpdateAbilitySliders()
    {
        if (turretUI == null)
            return;

        if (turretUI.freezeSlider != null)
        {
            turretUI.freezeSlider.value =
                currentAbility == AbilityType.Freeze
                    ? GetAbilityProgress()
                    : GetCooldownProgress(
                        freezeTimer, freezeCooldown
                    );
        }

        if (turretUI.fireSlider != null)
        {
            turretUI.fireSlider.value =
                currentAbility == AbilityType.Fire
                    ? GetAbilityProgress()
                    : GetCooldownProgress(
                        fireTimer, fireCooldown
                    );
        }

        if (turretUI.poisonSlider != null)
        {
            turretUI.poisonSlider.value =
                currentAbility == AbilityType.Poison
                    ? GetAbilityProgress()
                    : GetCooldownProgress(
                        poisonTimer, poisonCooldown
                    );
        }
    }

    private float GetAbilityProgress()
    {
        if (abilityDuration <= 0f)
            return 0f;

        return Mathf.Clamp01(
            abilityTimer / abilityDuration
        );
    }

    private float GetCooldownProgress(
        float currentTimer,
        float cooldown)
    {
        if (cooldown <= 0f)
            return 1f;

        return Mathf.Clamp01(
            1f - currentTimer / cooldown
        );
    }

    // GameFlowManager is the source of truth for the battle phase.
    private bool CanActivateCombatAbility()
    {
        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        return gameFlow != null &&
               gameFlow.CurrentPhase == GamePhase.Combat &&
               isOperational &&
               currentAbility == AbilityType.None;
    }

    private void RefreshAbilityButtonStates()
    {
        if (turretUI == null)
            return;

        bool canUseAbility = CanActivateCombatAbility();

        turretUI.SetAbilityAvailability(
            canUseAbility && freezeTimer <= 0f,
            canUseAbility && fireTimer <= 0f,
            canUseAbility && poisonTimer <= 0f
        );
    }

    public void ActivateFreeze()
    {
        if (!CanActivateCombatAbility() || freezeTimer > 0f)
        {
            return;
        }

        currentAbility = AbilityType.Freeze;
        abilityTimer = abilityDuration;
        freezeTimer = freezeCooldown;
        RefreshAbilityButtonStates();
    }

    public void ActivateFire()
    {
        if (!CanActivateCombatAbility() || fireTimer > 0f)
        {
            return;
        }

        currentAbility = AbilityType.Fire;
        abilityTimer = abilityDuration;
        fireTimer = fireCooldown;
        RefreshAbilityButtonStates();
    }

    public void ActivatePoison()
    {
        if (!CanActivateCombatAbility() || poisonTimer > 0f)
        {
            return;
        }

        currentAbility = AbilityType.Poison;
        abilityTimer = abilityDuration;
        poisonTimer = poisonCooldown;
        RefreshAbilityButtonStates();
    }

    private void OnDestroy()
    {
        if (myUIInstance != null)
            Destroy(myUIInstance);
    }
}
