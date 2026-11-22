
using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CoreHealth : MonoBehaviour
{
    [Header("Core Settings")]
    [SerializeField, Min(1)]
    private int maxHealth = 100;

    private int currentHealth;
    private bool isDestroyed;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public bool IsDestroyed => isDestroyed;

    // Сообщает интерфейсу об изменении здоровья.
    public event Action<int, int> HealthChanged;

    // Вызывается только один раз при уничтожении ядра.
    public event Action CoreDestroyed;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;
        isDestroyed = false;
    }

    /// <summary>
    /// Наносит ядру урон.
    /// </summary>
    public void TakeDamage(int amount)
    {
        if (isDestroyed || amount <= 0)
            return;

        currentHealth = amount >= currentHealth
            ? 0
            : currentHealth - amount;

        HealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log(
            $"[CoreHealth] Ядро получило {amount} урона. " +
            $"Здоровье: {currentHealth}/{maxHealth}."
        );

        if (currentHealth <= 0)
        {
            DestroyCore();
        }
    }

    private void DestroyCore()
    {
        if (isDestroyed)
            return;

        isDestroyed = true;

        Debug.LogError("[CoreHealth] ЯДРО УНИЧТОЖЕНО!");

        CoreDestroyed?.Invoke();
    }

    /// <summary>
    /// Восстанавливает ядро для нового игрового цикла.
    /// </summary>
    public void ResetHealth()
    {
        currentHealth = maxHealth;
        isDestroyed = false;

        HealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log(
            $"[CoreHealth] Здоровье ядра восстановлено: " +
            $"{currentHealth}/{maxHealth}."
        );
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
    }
#endif
}

