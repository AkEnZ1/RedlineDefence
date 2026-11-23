
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CoreEmergencyHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private CoreEmergencyProtocol emergencyProtocol;

    [SerializeField]
    private GameObject panelRoot;

    [SerializeField]
    private CanvasGroup canvasGroup;

    [Header("Text")]
    [SerializeField]
    private TMP_Text titleText;

    [SerializeField]
    private TMP_Text bonusText;

    [SerializeField]
    private TMP_Text timerText;

    [Header("Timer")]
    [SerializeField]
    private Slider timerSlider;

    [SerializeField, Min(0.1f)]
    private float displayDuration = 10f;

    [Header("Animation")]
    [SerializeField, Min(0.1f)]
    private float pulseFrequency = 2f;

    private bool wasActive;

    private void Awake()
    {
        if (emergencyProtocol == null)
        {
            emergencyProtocol =
                FindFirstObjectByType<CoreEmergencyProtocol>();
        }

        if (panelRoot == null)
        {
            Debug.LogWarning(
                "[CoreEmergencyHUD] Panel Root not assigned.",
                this
            );

            return;
        }

        if (canvasGroup == null)
        {
            canvasGroup =
                panelRoot.GetComponent<CanvasGroup>();
        }

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (titleText != null)
        {
            titleText.text =
                "EMERGENCY PROTOCOL ACTIVE";
        }

        if (bonusText != null)
        {
            bonusText.text = "DAMAGE +30%";
        }

        if (timerText != null)
        {
            timerText.text = "TIME LEFT: 10s";
        }

        if (timerSlider != null)
        {
            timerSlider.minValue = 0f;
            timerSlider.maxValue = 1f;
            timerSlider.wholeNumbers = false;
            timerSlider.interactable = false;
            timerSlider.value = 1f;
        }

        panelRoot.SetActive(false);
    }

    private void Update()
    {
        if (emergencyProtocol == null)
        {
            emergencyProtocol =
                FindFirstObjectByType<CoreEmergencyProtocol>();
        }

        bool isActive =
            emergencyProtocol != null &&
            emergencyProtocol.IsActive;

        if (isActive)
        {
            if (!wasActive && panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            float remainingSeconds =
                Mathf.Max(
                    0f,
                    emergencyProtocol.RemainingSeconds
                );

            if (timerText != null)
            {
                timerText.text =
                    $"TIME LEFT: {Mathf.CeilToInt(remainingSeconds)}s";
            }

            if (timerSlider != null)
            {
                timerSlider.value =
                    Mathf.Clamp01(
                        remainingSeconds / displayDuration
                    );
            }

            if (canvasGroup != null)
            {
                float pulse =
                    0.5f + 0.5f * Mathf.Sin(
                        Time.time * pulseFrequency *
                        Mathf.PI * 2f
                    );

                canvasGroup.alpha =
                    Mathf.Lerp(0.8f, 1f, pulse);
            }
        }
        else if (wasActive)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        wasActive = isActive;
    }

    private void OnDisable()
    {
        wasActive = false;

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }
}
