
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class TurretUI : MonoBehaviour, IPointerClickHandler
{
    [Header("Ability Buttons")]
    public Button freezeButton;
    public Button fireButton;
    public Button poisonButton;

    [Header("Ability Sliders")]
    public Slider freezeSlider;
    public Slider fireSlider;
    public Slider poisonSlider;

    [Header("Compact Header")]
    [SerializeField] private TMP_Text turretNameText;
    [SerializeField] private TMP_Text conditionText;
    [SerializeField] private TMP_Text durabilityText;
    [SerializeField] private Slider durabilitySlider;
    [SerializeField] private Image durabilityFill;
    [SerializeField] private Graphic headerRaycastArea;

    [Header("Expandable Panel")]
    [SerializeField] private CanvasGroup expandedGroup;
    [SerializeField] private Graphic expandedRaycastArea;
    [SerializeField] private Button repairButton;
    [SerializeField] private TMP_Text repairButtonText;

    [SerializeField, Min(0.1f)]
    private float fadeSpeed = 8f;

    [Header("Durability Colors")]
    [SerializeField]
    private Color healthyColor =
        new Color(0.20f, 0.82f, 0.74f);

    [SerializeField]
    private Color damagedColor =
        new Color(1f, 0.67f, 0.26f);

    [SerializeField]
    private Color destroyedColor =
        new Color(0.94f, 0.28f, 0.32f);

    // Only one turret panel may be expanded.
    private static TurretUI openedUI;

    private readonly List<RaycastResult> raycastResults =
        new List<RaycastResult>();

    private TurretHealth health;
    private ScrapResourceManager resources;
    private GameFlowManager gameFlow;

    private bool isExpanded;

    private bool freezeReady;
    private bool fireReady;
    private bool poisonReady;

    private bool IsCombat =>
        gameFlow != null &&
        gameFlow.CurrentPhase == GamePhase.Combat;

    private bool IsResult =>
        gameFlow != null &&
        gameFlow.CurrentPhase == GamePhase.Result;

    // --------------------------------------------------
    // UNITY LIFECYCLE
    // --------------------------------------------------

    private void Awake()
    {
        ConfigureCanvasCamera();
        ConfigureRaycastTargets();

        if (expandedGroup != null)
        {
            expandedGroup.alpha = 0f;
            expandedGroup.interactable = false;
            expandedGroup.blocksRaycasts = false;
        }

        if (repairButton != null)
        {
            repairButton.onClick.AddListener(
                OnRepairClicked
            );
        }
    }

    private void Start()
    {
        ConfigureCanvasCamera();
        ConnectGameFlow();

        RefreshTurretName();
        RefreshHealth();
        RefreshRepair();
        RefreshAbilityButtons();
    }

    private void Update()
    {
        // Close the panel when the game is paused
        // or the battle has ended.
        if ((Time.timeScale <= 0f || IsResult) &&
            isExpanded)
        {
            SetExpanded(false);
        }

        // The project uses the new Input System.
        if (isExpanded && Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (!IsPointerOverThisUI())
                {
                    SetExpanded(false);
                }
            }
        }

        // Smooth opening / closing animation.
        if (expandedGroup != null)
        {
            float targetAlpha = isExpanded ? 1f : 0f;

            expandedGroup.alpha = Mathf.MoveTowards(
                expandedGroup.alpha,
                targetAlpha,
                Time.unscaledDeltaTime * fadeSpeed
            );
        }
    }

    // --------------------------------------------------
    // INITIALIZATION
    // --------------------------------------------------

    public void Initialize(TurretHealth newHealth)
    {
        UnsubscribeHealthAndResources();

        health = newHealth;
        resources = ScrapResourceManager.Instance;

        if (health != null)
        {
            health.ConditionChanged += OnConditionChanged;
        }

        if (resources != null)
        {
            resources.BalanceChanged += OnBalanceChanged;
        }

        ConnectGameFlow();

        RefreshTurretName();
        RefreshHealth();
        RefreshRepair();
        RefreshAbilityButtons();
    }

    // Called by Turret.cs.
    // Receives the actual availability of each ability.
    public void SetAbilityAvailability(
        bool canFreeze,
        bool canFire,
        bool canPoison)
    {
        freezeReady = canFreeze;
        fireReady = canFire;
        poisonReady = canPoison;

        RefreshAbilityButtons();
    }

    // --------------------------------------------------
    // PANEL INTERACTION
    // --------------------------------------------------

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (Time.timeScale <= 0f || IsResult)
            return;

        if (headerRaycastArea == null)
            return;

        GameObject clickedObject =
            eventData.pointerCurrentRaycast.gameObject;

        if (clickedObject == null)
            return;

        // Open/close only when the header is clicked.
        bool clickedHeader =
            clickedObject == headerRaycastArea.gameObject ||
            clickedObject.transform.IsChildOf(
                headerRaycastArea.transform
            );

        if (!clickedHeader)
            return;

        SetExpanded(!isExpanded);
    }

    private void SetExpanded(bool expanded)
    {
        // Close the previously opened turret UI.
        if (expanded &&
            openedUI != null &&
            openedUI != this)
        {
            openedUI.SetExpanded(false);
        }

        isExpanded = expanded;

        if (expanded)
        {
            openedUI = this;
        }
        else if (openedUI == this)
        {
            openedUI = null;
        }

        if (expandedGroup != null)
        {
            expandedGroup.interactable = expanded;
            expandedGroup.blocksRaycasts = expanded;
        }
    }

    private bool IsPointerOverThisUI()
    {
        if (EventSystem.current == null)
            return false;

        if (Mouse.current == null)
            return false;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        PointerEventData pointerData =
            new PointerEventData(EventSystem.current)
            {
                position = mousePosition
            };

        raycastResults.Clear();

        EventSystem.current.RaycastAll(
            pointerData,
            raycastResults
        );

        foreach (RaycastResult result in raycastResults)
        {
            if (result.gameObject == null)
                continue;

            Transform hitTransform =
                result.gameObject.transform;

            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
            {
                return true;
            }
        }

        return false;
    }

    // --------------------------------------------------
    // GAME PHASES
    // --------------------------------------------------

    private void ConnectGameFlow()
    {
        GameFlowManager found =
            FindFirstObjectByType<GameFlowManager>();

        if (gameFlow == found)
            return;

        if (gameFlow != null)
        {
            gameFlow.PhaseChanged -= OnPhaseChanged;
        }

        gameFlow = found;

        if (gameFlow != null)
        {
            gameFlow.PhaseChanged += OnPhaseChanged;
        }
        else
        {
            Debug.LogWarning(
                "[TurretUI] GameFlowManager not found. " +
                "Ability buttons will remain disabled.",
                this
            );
        }
    }

    private void OnPhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Result)
        {
            SetExpanded(false);
        }

        RefreshAbilityButtons();
        RefreshRepair();
    }

    private void RefreshAbilityButtons()
    {
        bool canUseAbilities = IsCombat;

        if (freezeButton != null)
        {
            freezeButton.interactable =
                canUseAbilities && freezeReady;
        }

        if (fireButton != null)
        {
            fireButton.interactable =
                canUseAbilities && fireReady;
        }

        if (poisonButton != null)
        {
            poisonButton.interactable =
                canUseAbilities && poisonReady;
        }
    }

    // --------------------------------------------------
    // CANVAS SETTINGS
    // --------------------------------------------------

    private void ConfigureCanvasCamera()
    {
        Canvas canvas = GetComponent<Canvas>();

        if (canvas == null)
            return;

        if (canvas.renderMode != RenderMode.WorldSpace)
            return;

        Camera targetCamera = Camera.main;

        if (targetCamera == null)
        {
            targetCamera = FindFirstObjectByType<Camera>();
        }

        if (targetCamera != null)
        {
            canvas.worldCamera = targetCamera;
        }
    }

    private void ConfigureRaycastTargets()
    {
        // Decorative UI elements should not block
        // turret building or mouse interactions.
        Graphic[] graphics =
            GetComponentsInChildren<Graphic>(true);

        foreach (Graphic graphic in graphics)
        {
            graphic.raycastTarget = false;
        }

        // The header receives clicks.
        if (headerRaycastArea != null)
        {
            headerRaycastArea.raycastTarget = true;
        }
        else
        {
            Debug.LogWarning(
                "[TurretUI] Header Raycast Area is missing.",
                this
            );
        }

        // The expanded panel receives pointer events
        // only while its CanvasGroup allows raycasts.
        if (expandedRaycastArea != null)
        {
            expandedRaycastArea.raycastTarget = true;
        }

        EnableButtonRaycast(freezeButton);
        EnableButtonRaycast(fireButton);
        EnableButtonRaycast(poisonButton);
        EnableButtonRaycast(repairButton);
    }

    private static void EnableButtonRaycast(Button button)
    {
        if (button == null)
            return;

        Graphic targetGraphic = button.targetGraphic;

        if (targetGraphic == null)
        {
            targetGraphic = button.GetComponent<Graphic>();
        }

        if (targetGraphic != null)
        {
            targetGraphic.raycastTarget = true;
        }
    }

    // --------------------------------------------------
    // TURRET NAME
    // --------------------------------------------------

    private void RefreshTurretName()
    {
        if (turretNameText == null)
            return;

        string displayName = "“”–≈À‹";

        if (health != null)
        {
            Turret turret =
                health.GetComponentInChildren<Turret>(true);

            if (turret != null &&
                turret.turretData != null &&
                !string.IsNullOrWhiteSpace(
                    turret.turretData.turretName
                ))
            {
                displayName =
                    turret.turretData.turretName;
            }
        }

        turretNameText.text =
            displayName.ToUpperInvariant();
    }

    // --------------------------------------------------
    // DURABILITY
    // --------------------------------------------------

    private void RefreshHealth()
    {
        if (health == null)
            return;

        if (durabilitySlider != null)
        {
            durabilitySlider.minValue = 0f;
            durabilitySlider.maxValue = 1f;
            durabilitySlider.interactable = false;

            durabilitySlider.SetValueWithoutNotify(
                health.Durability01
            );
        }

        if (durabilityText != null)
        {
            durabilityText.text =
                $"{Mathf.CeilToInt(health.CurrentDurability)} / " +
                $"{Mathf.CeilToInt(health.MaxDurability)}";
        }

        Color statusColor;
        string statusText;

        if (health.IsRepairing)
        {
            statusText = "–≈ÃŒÕ“";
            statusColor = damagedColor;
        }
        else
        {
            switch (health.Condition)
            {
                case TurretCondition.Damaged:
                    statusText = "œŒ¬–≈∆ƒ≈Õ¿";
                    statusColor = damagedColor;
                    break;

                case TurretCondition.Destroyed:
                    statusText = "”Õ»◊“Œ∆≈Õ¿";
                    statusColor = destroyedColor;
                    break;

                default:
                    statusText = "»—œ–¿¬Õ¿";
                    statusColor = healthyColor;
                    break;
            }
        }

        if (conditionText != null)
        {
            conditionText.text = statusText;
            conditionText.color = statusColor;
        }

        if (durabilityFill != null)
        {
            durabilityFill.color = statusColor;
        }
    }

    // --------------------------------------------------
    // REPAIR
    // --------------------------------------------------

    private void RefreshRepair()
    {
        if (repairButton == null)
            return;

        bool needsRepair =
            health != null &&
            health.CurrentDurability < health.MaxDurability;

        repairButton.gameObject.SetActive(needsRepair);

        if (!needsRepair)
            return;

        bool phaseAllowsRepair =
            gameFlow != null &&
            (gameFlow.CurrentPhase == GamePhase.Preparation ||
             gameFlow.CurrentPhase == GamePhase.Combat);

        bool canRepair =
            phaseAllowsRepair &&
            health.CanStartRepair(out _);

        repairButton.interactable = canRepair;

        if (repairButtonText != null)
        {
            if (health.IsRepairing)
            {
                repairButtonText.text = "»ƒ®“ –≈ÃŒÕ“...";
            }
            else
            {
                repairButtonText.text =
                    $"–≈ÃŒÕ“ ∑ {health.CurrentRepairCost} ÀŒÃ¿";
            }
        }
    }

    private void OnRepairClicked()
    {
        if (health == null || gameFlow == null)
            return;

        GamePhase phase = gameFlow.CurrentPhase;

        if (phase != GamePhase.Preparation &&
            phase != GamePhase.Combat)
        {
            return;
        }

        if (!health.CanStartRepair(out _))
            return;

        health.StartRepair();

        RefreshHealth();
        RefreshRepair();
    }

    // --------------------------------------------------
    // EVENTS
    // --------------------------------------------------

    private void OnConditionChanged(
        TurretCondition condition,
        float current,
        float maximum)
    {
        RefreshHealth();
        RefreshRepair();
    }

    private void OnBalanceChanged(int newBalance)
    {
        RefreshRepair();
    }

    private void UnsubscribeHealthAndResources()
    {
        if (health != null)
        {
            health.ConditionChanged -= OnConditionChanged;
        }

        if (resources != null)
        {
            resources.BalanceChanged -= OnBalanceChanged;
        }
    }

    private void OnDestroy()
    {
        if (openedUI == this)
        {
            openedUI = null;
        }

        UnsubscribeHealthAndResources();

        if (gameFlow != null)
        {
            gameFlow.PhaseChanged -= OnPhaseChanged;
        }

        if (repairButton != null)
        {
            repairButton.onClick.RemoveListener(
                OnRepairClicked
            );
        }
    }
}
