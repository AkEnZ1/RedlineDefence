
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(UIFollower))]
public sealed class TurretUpgradeOpenUI : MonoBehaviour
{
    [Header("Upgrade Button")]
    [SerializeField] private Button upgradeButton;

    private UIFollower follower;
    private Transform currentTarget;
    private TurretIndividualUpgrades currentUpgrades;
    private GameFlowManager gameFlow;

    private void Awake()
    {
        follower = GetComponent<UIFollower>();
    }

    private void Start()
    {
        gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (upgradeButton != null)
        {
            upgradeButton.onClick.AddListener(OpenUpgrades);

            Graphic targetGraphic = upgradeButton.targetGraphic;

            if (targetGraphic == null)
                targetGraphic = upgradeButton.GetComponent<Graphic>();

            if (targetGraphic != null)
                targetGraphic.raycastTarget = true;
        }
    }

    private void Update()
    {
        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlowManager>();

        if (follower == null)
            return;

        if (currentTarget != follower.target)
        {
            currentTarget = follower.target;

            currentUpgrades = currentTarget != null
                ? currentTarget.GetComponent<TurretIndividualUpgrades>()
                : null;
        }

        bool hasPlacedTurret =
            currentUpgrades != null &&
            currentUpgrades.GetComponent<TurretHealth>() != null;

        bool canShow =
            hasPlacedTurret &&
            gameFlow != null &&
            gameFlow.CurrentPhase == GamePhase.Preparation &&
            Time.timeScale > 0f;

        if (upgradeButton != null &&
            upgradeButton.gameObject.activeSelf != canShow)
        {
            upgradeButton.gameObject.SetActive(canShow);
        }
    }

    private void OpenUpgrades()
    {
        if (currentUpgrades == null)
            return;

        TurretUpgradePanelUI panel =
            TurretUpgradePanelUI.Instance;

        if (panel == null)
        {
            Debug.LogWarning(
                "[TurretUpgradeOpenUI] Панель улучшений не найдена.",
                this
            );

            return;
        }

        panel.OpenFor(currentUpgrades);
    }

    private void OnDestroy()
    {
        if (upgradeButton != null)
            upgradeButton.onClick.RemoveListener(OpenUpgrades);
    }
}
