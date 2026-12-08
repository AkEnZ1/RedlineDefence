
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(UIFollower))]
public sealed class TurretCoolingUI : MonoBehaviour
{
    [Header("Cooling Button")]
    [SerializeField] private Button coolingButton;
    [SerializeField] private TMP_Text coolingButtonText;

    private UIFollower follower;
    private Transform currentTarget;
    private TurretManualCooling manualCooling;

    private void Awake()
    {
        follower = GetComponent<UIFollower>();
    }

    private void Start()
    {
        if (coolingButton != null)
        {
            coolingButton.onClick.AddListener(OnCoolingClicked);

            Graphic buttonGraphic = coolingButton.targetGraphic;

            if (buttonGraphic == null)
                buttonGraphic = coolingButton.GetComponent<Graphic>();

            if (buttonGraphic != null)
                buttonGraphic.raycastTarget = true;
        }

        RefreshButton();
    }

    private void Update()
    {
        if (follower == null)
            return;

        if (currentTarget != follower.target)
        {
            currentTarget = follower.target;

            manualCooling = currentTarget != null
                ? currentTarget.GetComponent<TurretManualCooling>()
                : null;
        }

        RefreshButton();
    }

    private void RefreshButton()
    {
        if (coolingButton == null)
            return;

        bool hasCooling = manualCooling != null;

        if (coolingButton.gameObject.activeSelf != hasCooling)
            coolingButton.gameObject.SetActive(hasCooling);

        if (!hasCooling)
            return;

        TurretCoolingAvailability availability =
            manualCooling.GetAvailability();

        coolingButton.interactable =
            availability == TurretCoolingAvailability.Ready;

        if (coolingButtonText == null)
            return;

        switch (availability)
        {
            case TurretCoolingAvailability.Ready:
                coolingButtonText.text =
                    $"VENT COOLING - {manualCooling.ScrapCost} SCRAP";
                break;

            case TurretCoolingAvailability.NotInCombat:
                coolingButtonText.text = "COMBAT ONLY";
                break;

            case TurretCoolingAvailability.GamePaused:
                coolingButtonText.text = "GAME PAUSED";
                break;

            case TurretCoolingAvailability.TurretUnavailable:
                coolingButtonText.text = "VENT UNAVAILABLE";
                break;

            case TurretCoolingAvailability.CoolingDown:
                int seconds = Mathf.CeilToInt(
                    manualCooling.RemainingCooldown
                );

                coolingButtonText.text =
                    $"VENT READY IN {seconds}s";
                break;

            case TurretCoolingAvailability.TemperatureTooLow:
                coolingButtonText.text =
                    $"VENT AT {manualCooling.MinimumHeatPercent:0}% HEAT";
                break;

            case TurretCoolingAvailability.InsufficientScrap:
                coolingButtonText.text =
                    $"NEED {manualCooling.ScrapCost} SCRAP";
                break;

            case TurretCoolingAvailability.MissingResources:
                coolingButtonText.text = "SCRAP SYSTEM MISSING";
                break;
        }
    }

    private void OnCoolingClicked()
    {
        if (manualCooling == null)
            return;

        if (manualCooling.TryCool())
            RefreshButton();
    }

    private void OnDestroy()
    {
        if (coolingButton != null)
        {
            coolingButton.onClick.RemoveListener(
                OnCoolingClicked
            );
        }
    }
}
