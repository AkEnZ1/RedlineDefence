using System.Collections;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    private enum ResolutionReason
    {
        Killed,
        ReachedCore,
        Despawned,
        Detonated
    }

    private enum BehaviorMode
    {
        MoveToCore,
        KamikazeTurret
    }

    [Header("Основные характеристики")]
    [Min(1f)] public float maxHealth = 100f;
    [Min(0f)] public float speed = 2f;
    [Min(0)] public int damageToCore = 10;
    public Transform[] waypoints;

    [Header("Награда")]
    [Min(0)] public int scrapReward = 10;

    [Header("Поведение врага")]
    [SerializeField] private BehaviorMode behaviorMode = BehaviorMode.MoveToCore;

    [Header("Настройки камикадзе")]
    [SerializeField, Min(0.1f)] private float turretSearchRadius = 50f;
    [SerializeField, Min(0.1f)] private float turretSearchInterval = 0.5f;
    [SerializeField, Min(0.1f)] private float detonationDistance = 1.5f;
    [SerializeField, Min(0f)] private float explosionRadius = 2.5f;
    [SerializeField, Min(0f)] private float explosionDamage = 45f;

    private float currentHealth;
    private int targetWaypointIndex;

    private Color[] originalColors;
    private Vector3 pathOffset;
    private float originalSpeed;

    private bool isFrozen;
    private bool isOnFire;
    private bool isPoisoned;
    private bool isResolved;

    private Material[] materials;
    private Color[] originalEmissions;

    private WaveManager waveManager;
    private CoreHealth coreHealth;

    private TurretHealth currentTurretTarget;

    /// <summary>
    /// Менеджеры передаются из WaveManager при создании врага.
    /// </summary>
    public void Initialize(
        WaveManager owner,
        CoreHealth core)
    {
        waveManager = owner;
        coreHealth = core;
    }

    public void SetOffset(Vector3 offset)
    {
        pathOffset = offset;
    }

    private void Start()
    {
        currentHealth = maxHealth;
        originalSpeed = speed;

        Renderer[] renderers =
            GetComponentsInChildren<Renderer>();

        materials = new Material[renderers.Length];
        originalColors = new Color[renderers.Length];
        originalEmissions = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            materials[i] = renderers[i].material;
            originalColors[i] = materials[i].color;

            if (materials[i].HasProperty("_EmissionColor"))
            {
                originalEmissions[i] =
                    materials[i].GetColor("_EmissionColor");
            }
        }

        // Для камикадзе сразу ищем турель и затем периодически
        // обновляем цель, чтобы переключаться на другую турель,
        // если текущая была уничтожена.
        if (behaviorMode == BehaviorMode.KamikazeTurret)
        {
            UpdateTurretTarget();

            float searchInterval = Mathf.Max(0.1f, turretSearchInterval);

            InvokeRepeating(
                nameof(UpdateTurretTarget),
                searchInterval,
                searchInterval
            );
        }
    }

    private void Update()
    {
        if (isResolved)
            return;

        if (behaviorMode == BehaviorMode.KamikazeTurret)
            MoveTowardTurret();
        else
            MoveAlongPath();
    }

    /// <summary>
    /// Ищет ближайшую не уничтоженную турель в пределах радиуса поиска.
    /// Ремонтируемые турели также могут стать целью.
    /// </summary>
    private void UpdateTurretTarget()
    {
        if (isResolved)
            return;

        TurretHealth[] turrets =
            FindObjectsByType<TurretHealth>(FindObjectsSortMode.None);

        float bestDistanceSqr = turretSearchRadius * turretSearchRadius;
        TurretHealth bestTarget = null;

        foreach (TurretHealth turretHealth in turrets)
        {
            if (turretHealth == null ||
                turretHealth.IsDestroyed ||
                !turretHealth.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector3 direction =
                turretHealth.transform.position - transform.position;

            direction.y = 0f;

            float distanceSqr = direction.sqrMagnitude;

            if (distanceSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distanceSqr;
                bestTarget = turretHealth;
            }
        }

        currentTurretTarget = bestTarget;
    }

    /// <summary>
    /// Камикадзе движется прямо к выбранной турели.
    /// Если доступных турелей нет, он возвращается к обычному маршруту к ядру.
    /// </summary>
    private void MoveTowardTurret()
    {
        if (currentTurretTarget != null &&
            (currentTurretTarget.IsDestroyed ||
             !currentTurretTarget.gameObject.activeInHierarchy))
        {
            // Следующий поиск выполнится по InvokeRepeating.
            // До этого времени враг продолжит движение к ядру.
            currentTurretTarget = null;
        }

        if (currentTurretTarget == null)
        {
            MoveAlongPath();
            return;
        }

        Vector3 direction =
            currentTurretTarget.transform.position - transform.position;

        // Движение выполняется по плоскости игрового поля.
        direction.y = 0f;

        float distanceSqr = direction.sqrMagnitude;
        float detonationDistanceSqr =
            detonationDistance * detonationDistance;

        if (distanceSqr <= detonationDistanceSqr)
        {
            Detonate();
            return;
        }

        Vector3 moveDirection = direction.normalized;

        transform.position +=
            moveDirection * speed * Time.deltaTime;

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation =
                Quaternion.LookRotation(-moveDirection);
        }
    }

    /// <summary>
    /// Наносит урон выбранной турели и всем другим турелям
    /// в радиусе взрыва. Самоподрыв не считается убийством врага
    /// и не выдаёт награду за уничтожение.
    /// </summary>
    private void Detonate()
    {
        if (isResolved)
            return;

        Vector3 explosionPosition = transform.position;
        float radius = Mathf.Max(0f, explosionRadius);
        float radiusSqr = radius * radius;

        TurretHealth[] turrets =
            FindObjectsByType<TurretHealth>(FindObjectsSortMode.None);

        int damagedTurrets = 0;

        foreach (TurretHealth turretHealth in turrets)
        {
            if (turretHealth == null || turretHealth.IsDestroyed)
                continue;

            Vector3 direction =
                turretHealth.transform.position - explosionPosition;

            direction.y = 0f;

            bool isPrimaryTarget =
                turretHealth == currentTurretTarget;

            bool isInsideExplosion =
                radius > 0f && direction.sqrMagnitude <= radiusSqr;

            if (!isPrimaryTarget && !isInsideExplosion)
                continue;

            turretHealth.TakeDamage(explosionDamage);
            damagedTurrets++;
        }

        Debug.Log(
            $"[Enemy] Камикадзе '{name}' взорвался. " +
            $"Урон: {explosionDamage}, затронуто турелей: {damagedTurrets}."
        );

        ResolveEnemy(ResolutionReason.Detonated);
    }

    private void MoveAlongPath()
    {
        if (waypoints == null ||
            waypoints.Length == 0 ||
            targetWaypointIndex >= waypoints.Length)
        {
            return;
        }

        Transform targetWaypoint =
            waypoints[targetWaypointIndex];

        if (targetWaypoint == null)
            return;

        Vector3 actualTargetPosition =
            targetWaypoint.position + pathOffset;

        actualTargetPosition.y = transform.position.y;

        Vector3 direction =
            actualTargetPosition - transform.position;

        Vector3 separation = Vector3.zero;

        float separationRadius = 1.5f;
        float separationForce = 2f;

        Collider[] nearbyEnemies =
            Physics.OverlapSphere(
                transform.position,
                separationRadius
            );

        foreach (Collider col in nearbyEnemies)
        {
            if (col.gameObject != gameObject &&
                col.CompareTag("Enemy"))
            {
                Vector3 pushDirection =
                    transform.position - col.transform.position;

                pushDirection.y = 0f;

                float distance = pushDirection.magnitude;

                if (distance > 0.01f)
                {
                    separation +=
                        pushDirection.normalized / distance;
                }
            }
        }

        Vector3 moveDirection =
            direction.normalized + separation * separationForce;

        transform.Translate(
            moveDirection.normalized * speed * Time.deltaTime,
            Space.World
        );

        if (Vector3.Distance(
                transform.position,
                actualTargetPosition) <= 0.2f)
        {
            targetWaypointIndex++;

            if (targetWaypointIndex >= waypoints.Length)
            {
                ReachCore();
            }
            else
            {
                Transform nextWaypoint =
                    waypoints[targetWaypointIndex];

                if (nextWaypoint == null)
                    return;

                Vector3 nextTarget =
                    nextWaypoint.position + pathOffset;

                nextTarget.y = transform.position.y;

                Vector3 lookDirection =
                    nextTarget - transform.position;

                if (lookDirection != Vector3.zero)
                {
                    transform.rotation =
                        Quaternion.LookRotation(-lookDirection);
                }
            }
        }
    }

    public void TakeDamage(int amount)
    {
        if (isResolved || amount <= 0)
            return;

        currentHealth -= amount;

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        StartCoroutine(FlashRed());
    }

    private IEnumerator FlashRed()
    {
        SetStatusColor(Color.red, 3f);

        yield return new WaitForSeconds(0.1f);

        if (isResolved)
            yield break;

        if (isFrozen)
        {
            SetStatusColor(Color.cyan, 2f);
        }
        else if (isPoisoned)
        {
            SetStatusColor(Color.green, 1.5f);
        }
        else if (isOnFire)
        {
            SetStatusColor(Color.red, 3f);
        }
        else
        {
            ResetStatusColor();
        }
    }

    private void ReachCore()
    {
        ResolveEnemy(ResolutionReason.ReachedCore);
    }

    private void Die()
    {
        ResolveEnemy(ResolutionReason.Killed);
    }

    /// <summary>
    /// Используется WaveManager при остановке боя.
    /// </summary>
    public void Despawn()
    {
        ResolveEnemy(ResolutionReason.Despawned);
    }

    private void ResolveEnemy(ResolutionReason reason)
    {
        if (isResolved)
            return;

        // Сначала фиксируем исход, чтобы исключить повторную обработку.
        isResolved = true;

        // Убираем врага из списка активных врагов.
        if (waveManager != null)
        {
            waveManager.EnemyDefeated(this);
        }

        switch (reason)
        {
            case ResolutionReason.Killed:
                GiveKillReward();
                break;

            case ResolutionReason.ReachedCore:
                DamageCore();
                break;

            case ResolutionReason.Despawned:
            case ResolutionReason.Detonated:
                // Никаких наград и урона ядру.
                break;
        }

        Destroy(gameObject);
    }

    private void GiveKillReward()
    {
        if (scrapReward <= 0)
            return;

        ScrapResourceManager resourceManager =
            ScrapResourceManager.Instance;

        if (resourceManager == null)
        {
            Debug.LogWarning(
                "[Enemy] ScrapResourceManager не найден. " +
                "Награда не начислена."
            );

            return;
        }

        resourceManager.AddScrap(scrapReward);

        Debug.Log(
            $"[Enemy] Враг уничтожен. " +
            $"Награда: {scrapReward} лома."
        );
    }

    private void DamageCore()
    {
        if (coreHealth == null)
        {
            Debug.LogError(
                "[Enemy] CoreHealth не назначен. " +
                "Урон ядру не может быть нанесён."
            );

            return;
        }

        coreHealth.TakeDamage(damageToCore);
    }

    public void ApplyAbility(AbilityType type)
    {
        if (isResolved)
            return;

        if (type == AbilityType.Freeze && !isFrozen)
            StartCoroutine(FreezeRoutine());

        if (type == AbilityType.Fire && !isOnFire)
            StartCoroutine(FireRoutine());

        if (type == AbilityType.Poison && !isPoisoned)
            StartCoroutine(PoisonRoutine());
    }

    private IEnumerator FreezeRoutine()
    {
        isFrozen = true;

        float previousSpeed = speed;
        speed = originalSpeed * 0.4f;

        SetStatusColor(Color.cyan, 2f);

        yield return new WaitForSeconds(3f);

        if (isResolved)
            yield break;

        speed = previousSpeed;
        isFrozen = false;

        ResetStatusColor();
    }

    private IEnumerator FireRoutine()
    {
        isOnFire = true;

        for (int i = 0; i < 3; i++)
        {
            if (isResolved)
                yield break;

            SetStatusColor(Color.red, 3f);
            TakeDamage(10);

            if (isResolved)
                yield break;

            yield return new WaitForSeconds(1f);
        }

        isOnFire = false;
        ResetStatusColor();
    }

    private IEnumerator PoisonRoutine()
    {
        isPoisoned = true;

        for (int i = 0; i < 5; i++)
        {
            if (isResolved)
                yield break;

            SetStatusColor(Color.green, 1.5f);
            TakeDamage(4);

            if (isResolved)
                yield break;

            yield return new WaitForSeconds(1f);
        }

        isPoisoned = false;
        ResetStatusColor();
    }

    private void SetStatusColor(
        Color statusColor,
        float emissionIntensity)
    {
        if (materials == null)
            return;

        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] == null)
                continue;

            materials[i].color = statusColor;

            if (materials[i].HasProperty("_EmissionColor"))
            {
                materials[i].SetColor(
                    "_EmissionColor",
                    statusColor * emissionIntensity
                );
            }
        }
    }

    private void ResetStatusColor()
    {
        if (materials == null || originalColors == null)
            return;

        if (isFrozen || isOnFire || isPoisoned)
            return;

        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] == null)
                continue;

            materials[i].color = originalColors[i];

            if (materials[i].HasProperty("_EmissionColor") &&
                originalEmissions != null)
            {
                materials[i].SetColor(
                    "_EmissionColor",
                    originalEmissions[i]
                );
            }
        }
    }
}
