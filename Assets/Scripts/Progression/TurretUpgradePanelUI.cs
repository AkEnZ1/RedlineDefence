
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

    private IIndividualUpgradeTarget selectedTarget;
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
            damageButton.onClick.AddListener(BuyFirstUpgrade);

        if (fireRateButton != null)
            fireRateButton.onClick.AddListener(BuySecondUpgrade);

        if (rangeButton != null)
            rangeButton.onClick.AddListener(BuyThirdUpgrade);
    }

    private void Update()
    {
        if (upgradePanel == null || !upgradePanel.activeSelf)
            return;

        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        MonoBehaviour selectedComponent =
            selectedTarget as MonoBehaviour;

        if (selectedComponent == null ||
            !selectedComponent.isActiveAndEnabled ||
            gameFlow == null ||
            gameFlow.CurrentPhase != GamePhase.Preparation ||
            Time.timeScale <= 0f)
        {
            ClosePanel();
            return;
        }

        Refresh();
    }

    public void OpenFor(IIndividualUpgradeTarget upgradeTarget)
    {
        MonoBehaviour targetComponent =
            upgradeTarget as MonoBehaviour;

        if (!isActiveAndEnabled ||
            targetComponent == null ||
            !targetComponent.isActiveAndEnabled)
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

        selectedTarget = upgradeTarget;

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

        selectedTarget = null;
    }

    private void BuyFirstUpgrade()
    {
        BuyUpgrade(0);
    }

    private void BuySecondUpgrade()
    {
        BuyUpgrade(1);
    }

    private void BuyThirdUpgrade()
    {
        BuyUpgrade(2);
    }

    private void BuyUpgrade(int index)
    {
        MonoBehaviour selectedComponent =
            selectedTarget as MonoBehaviour;

        if (selectedComponent == null ||
            !selectedComponent.isActiveAndEnabled ||
            index < 0 ||
            index >= selectedTarget.UpgradeCount)
        {
            return;
        }

        selectedTarget.TryPurchase(
            index,
            out statusMessage
        );

        Refresh();
    }

    private void Refresh()
    {
        MonoBehaviour selectedComponent =
            selectedTarget as MonoBehaviour;

        if (selectedComponent == null)
            return;

        Transform selectedTransform =
            selectedTarget.UpgradeTransform;

        if (turretNameText != null)
        {
            Vector3 position = selectedTransform.position;

            turretNameText.text =
                $"{selectedTarget.UpgradeDisplayName}\n" +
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

        RefreshRow(0, damageButton, damageText);
        RefreshRow(1, fireRateButton, fireRateText);
        RefreshRow(2, rangeButton, rangeText);

        if (statusText != null)
            statusText.text = statusMessage;
    }

    private void RefreshRow(
        int index,
        Button button,
        TMP_Text label)
    {
        MonoBehaviour selectedComponent =
            selectedTarget as MonoBehaviour;

        if (selectedComponent == null)
            return;

        bool isAvailable =
            index >= 0 &&
            index < selectedTarget.UpgradeCount;

        if (button != null &&
            button.gameObject.activeSelf != isAvailable)
        {
            button.gameObject.SetActive(isAvailable);
        }

        if (!isAvailable)
            return;

        int level = selectedTarget.GetLevel(index);
        int maxLevel = selectedTarget.GetMaxLevel(index);

        bool hasNextLevel =
            selectedTarget.TryGetNextPrice(
                index,
                out int price
            );

        bool canPurchase =
            selectedTarget.CanPurchase(index, out _);

        if (button != null)
            button.interactable = hasNextLevel && canPurchase;

        if (label == null)
            return;

        string title =
            selectedTarget.GetUpgradeTitle(index);

        string bonusText =
            selectedTarget.GetBonusText(index);

        string currentValue =
            selectedTarget.GetCurrentValueText(index);

        string nextLevelText = hasNextLevel
            ? $"УЛУЧШИТЬ: {price} SCRAP"
            : "МАКСИМАЛЬНЫЙ УРОВЕНЬ";

        label.text =
            $"{title} | УР. {level}/{maxLevel} | {bonusText}\n" +
            $"{currentValue} | {nextLevelText}";
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);

        if (damageButton != null)
            damageButton.onClick.RemoveListener(BuyFirstUpgrade);

        if (fireRateButton != null)
            fireRateButton.onClick.RemoveListener(BuySecondUpgrade);

        if (rangeButton != null)
            rangeButton.onClick.RemoveListener(BuyThirdUpgrade);

        if (Instance == this)
            Instance = null;
    }
}
