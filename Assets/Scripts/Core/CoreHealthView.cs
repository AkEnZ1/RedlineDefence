
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CoreHealthView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CoreHealth coreHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text healthText;

    [Header("Display")]
    [SerializeField] private string labelPrefix = "ЯДРО";

    private bool isSubscribed;

    private void Awake()
    {
        if (coreHealth == null)
        {
            coreHealth = FindObjectOfType<CoreHealth>();
        }
    }

    private void OnEnable()
    {
        if (coreHealth == null)
        {
            Debug.LogError(
                "[CoreHealthView] Не найден CoreHealth."
            );

            return;
        }

        coreHealth.HealthChanged += RefreshHealth;
        isSubscribed = true;

        RefreshHealth(
            coreHealth.CurrentHealth,
            coreHealth.MaxHealth
        );
    }

    private void OnDisable()
    {
        if (isSubscribed && coreHealth != null)
        {
            coreHealth.HealthChanged -= RefreshHealth;
            isSubscribed = false;
        }
    }

    private void RefreshHealth(int currentHealth, int maxHealth)
    {
        if (healthSlider != null)
        {
            healthSlider.minValue = 0;
            healthSlider.maxValue = maxHealth;
            healthSlider.wholeNumbers = true;
            healthSlider.value = currentHealth;
        }

        if (healthText != null)
        {
            healthText.text =
                $"{labelPrefix}: {currentHealth}/{maxHealth}";
        }
    }
}
