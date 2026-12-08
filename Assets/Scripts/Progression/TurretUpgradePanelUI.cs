
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TurretUpgradePanelUI : MonoBehaviour
{
    public static TurretUpgradePanelUI Instance
    {
        get;
        private set;
    }

    [Header("Panel")]
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private Button closeButton;

    [Header("Information")]
    [SerializeField] private TMP_Text turretNameText;
    [SerializeField] private TMP_Text scrapText;
    [SerializeField] private TMP_Text statusText;

    [Header("Upgrade Buttons")]
    [SerializeField] private Button damageButton;
    [SerializeField] private Button fireRateButton;
    [SerializeField] private Button rangeButton;

    [Header("Upgrade Labels")]
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text fireRateText;
    [SerializeField] private TMP_Text rangeText;

    private TurretIndividualUpgrades selectedTurret;
    private GameFlowManager gameFlow;

    private string statusMessage =
        "Выберите направление развития башни.";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "[TurretUpgradePanelUI] Найдена вторая панель улучшений.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;

        if (upgradePanel != null)
            upgradePanel.SetActive(false);
    }

    private void Start()
    {
        gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        if (damageButton != null)
            damageButton.onClick.AddListener(BuyDamage);

        if (fireRateButton != null)
            fireRateButton.onClick.AddListener(BuyFireRate);

        if (rangeButton != null)
            rangeButton.onClick.AddListener(BuyRange);
    }

    private void Update()
    {
        if (upgradePanel == null || !upgradePanel.activeSelf)
            return;

        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (selectedTurret == null ||
            gameFlow == null ||
            gameFlow.CurrentPhase != GamePhase.Preparation ||
            Time.timeScale <= 0f)
        {
            ClosePanel();
            return;
        }

        Refresh();
    }

    public void OpenFor(TurretIndividualUpgrades turretUpgrades)
    {
        if (!isActiveAndEnabled ||
            turretUpgrades == null ||
            turretUpgrades.Definition == null)
        {
            return;
        }

        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (gameFlow == null ||
            gameFlow.CurrentPhase != GamePhase.Preparation ||
            Time.timeScale <= 0f)
        {
            return;
        }

        selectedTurret = turretUpgrades;

        statusMessage =
            "Улучшения применяются только к выбранной башне.";

        if (upgradePanel != null)
            upgradePanel.SetActive(true);

        Refresh();
    }

    private void ClosePanel()
    {
        if (upgradePanel != null)
            upgradePanel.SetActive(false);

        selectedTurret = null;
    }

    private void BuyDamage()
    {
        BuyUpgrade(TurretUpgradeStat.Damage);
    }

    private void BuyFireRate()
    {
        BuyUpgrade(TurretUpgradeStat.FireRate);
    }

    private void BuyRange()
    {
        BuyUpgrade(TurretUpgradeStat.Range);
    }

    private void BuyUpgrade(TurretUpgradeStat stat)
    {
        if (selectedTurret == null)
            return;

        selectedTurret.TryPurchase(
            stat,
            out statusMessage
        );

        Refresh();
    }

    private void Refresh()
    {
        if (selectedTurret == null)
            return;

        TurretUpgradeDefinition definition =
            selectedTurret.Definition;

        if (turretNameText != null)
        {
            Vector3 position = selectedTurret.transform.position;

            turretNameText.text =
                $"{definition.DisplayName}\n" +
                $"ПОЗИЦИЯ: X {position.x:0.#}, Z {position.z:0.#}";
        }

        if (scrapText != null)
        {
            ScrapResourceManager resources =
                ScrapResourceManager.Instance;

            scrapText.text = resources != null
                ? $"SCRAP: {resources.CurrentScrap}"
                : "SCRAP: НЕДОСТУПЕН";
        }

        RefreshRow(
            TurretUpgradeStat.Damage,
            damageButton,
            damageText,
            "УРОН"
        );

        RefreshRow(
            TurretUpgradeStat.FireRate,
            fireRateButton,
            fireRateText,
            "СКОРОСТРЕЛЬНОСТЬ"
        );

        RefreshRow(
            TurretUpgradeStat.Range,
            rangeButton,
            rangeText,
            "ДАЛЬНОСТЬ"
        );

        if (statusText != null)
            statusText.text = statusMessage;
    }

    private void RefreshRow(
        TurretUpgradeStat stat,
        Button button,
        TMP_Text label,
        string title)
    {
        if (selectedTurret == null)
            return;

        int level = selectedTurret.GetLevel(stat);
        int maxLevel = selectedTurret.GetMaxLevel(stat);

        float bonus = selectedTurret.GetBonusPercent(stat);

        bool hasNextLevel =
            selectedTurret.TryGetNextPrice(
                stat,
                out int price
            );

        bool canPurchase =
            selectedTurret.CanPurchase(stat, out _);

        if (button != null)
            button.interactable = hasNextLevel && canPurchase;

        if (label == null)
            return;

        string currentValue;

        switch (stat)
        {
            case TurretUpgradeStat.Damage:
                currentValue =
                    $"{selectedTurret.CurrentDamage} урона";
                break;

            case TurretUpgradeStat.FireRate:
                currentValue =
                    $"{selectedTurret.CurrentFireRate:0.00} выстр./с";
                break;

            case TurretUpgradeStat.Range:
                currentValue =
                    $"{selectedTurret.CurrentRange:0.0} радиус";
                break;

            default:
                currentValue = string.Empty;
                break;
        }

        string nextLevelText = hasNextLevel
            ? $"УЛУЧШИТЬ: {price} SCRAP"
            : "МАКСИМАЛЬНЫЙ УРОВЕНЬ";

        label.text =
            $"{title} | УР. {level}/{maxLevel} | +{bonus:0.#}%\n" +
            $"{currentValue} | {nextLevelText}";
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);

        if (damageButton != null)
            damageButton.onClick.RemoveListener(BuyDamage);

        if (fireRateButton != null)
            fireRateButton.onClick.RemoveListener(BuyFireRate);

        if (rangeButton != null)
            rangeButton.onClick.RemoveListener(BuyRange);

        if (Instance == this)
            Instance = null;
    }
}
