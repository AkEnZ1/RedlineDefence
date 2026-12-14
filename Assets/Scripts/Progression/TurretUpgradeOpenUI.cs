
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
    private IIndividualUpgradeTarget currentUpgrades;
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
            currentUpgrades = FindUpgradeComponent(currentTarget);
        }

        MonoBehaviour upgradeComponent =
            currentUpgrades as MonoBehaviour;

        bool hasPlacedTower =
            upgradeComponent != null &&
            upgradeComponent.isActiveAndEnabled &&
            upgradeComponent.GetComponent<TurretHealth>() != null;

        bool canShow =
            hasPlacedTower &&
            gameFlow != null &&
            gameFlow.CurrentPhase == GamePhase.Preparation &&
            Time.timeScale > 0f;

        if (upgradeButton != null &&
            upgradeButton.gameObject.activeSelf != canShow)
        {
            upgradeButton.gameObject.SetActive(canShow);
        }
    }

    private IIndividualUpgradeTarget FindUpgradeComponent(
        Transform target)
    {
        if (target == null)
            return null;

        MonoBehaviour[] components =
            target.GetComponents<MonoBehaviour>();

        foreach (MonoBehaviour component in components)
        {
            if (component is IIndividualUpgradeTarget upgrades)
                return upgrades;
        }

        return null;
    }

    private void OpenUpgrades()
    {
        MonoBehaviour upgradeComponent =
            currentUpgrades as MonoBehaviour;

        if (upgradeComponent == null ||
            !upgradeComponent.isActiveAndEnabled)
        {
            return;
        }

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
        {
            upgradeButton.onClick.RemoveListener(OpenUpgrades);
        }
    }
}
