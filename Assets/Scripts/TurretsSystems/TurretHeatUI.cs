
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(UIFollower))]
public sealed class TurretHeatUI : MonoBehaviour
{
    [Header("Heat UI")]
    [SerializeField] private GameObject heatPanel;
    [SerializeField] private Slider heatSlider;
    [SerializeField] private TMP_Text heatStatusText;
    [SerializeField] private Image heatFill;

    [Header("Colors")]
    [SerializeField] private Color coolColor = new Color(0.2f, 0.75f, 0.85f);
    [SerializeField] private Color warmColor = new Color(1f, 0.63f, 0.2f);
    [SerializeField] private Color hotColor = new Color(0.95f, 0.2f, 0.22f);

    private UIFollower follower;
    private TurretOverheat overheat;

    private void Awake()
    {
        follower = GetComponent<UIFollower>();

        if (heatSlider != null)
        {
            heatSlider.minValue = 0f;
            heatSlider.maxValue = 1f;
            heatSlider.wholeNumbers = false;
            heatSlider.interactable = false;
            heatSlider.SetValueWithoutNotify(0f);
        }

        if (heatPanel != null)
            heatPanel.SetActive(false);
    }

    private void Update()
    {
        if (follower == null)
            return;

        TurretOverheat found = follower.target != null
            ? follower.target.GetComponent<TurretOverheat>()
            : null;

        if (found == overheat)
            return;

        Bind(found);
    }

    private void Bind(TurretOverheat next)
    {
        if (overheat != null)
            overheat.HeatChanged -= OnHeatChanged;

        overheat = next;

        if (heatPanel != null)
            heatPanel.SetActive(overheat != null);

        if (overheat == null)
            return;

        overheat.HeatChanged += OnHeatChanged;
        OnHeatChanged(overheat.Heat01, overheat.IsOverheated);
    }

    private void OnHeatChanged(float heat01, bool isOverheated)
    {
        if (heatSlider != null)
            heatSlider.SetValueWithoutNotify(heat01);

        Color color = heat01 >= 0.7f
            ? hotColor
            : heat01 >= 0.4f
                ? warmColor
                : coolColor;

        if (heatFill != null)
            heatFill.color = color;

        if (heatStatusText != null)
        {
            int percent = Mathf.CeilToInt(heat01 * 100f);
            heatStatusText.text = isOverheated
                ? $"OVERHEATED  {percent}%"
                : $"HEAT  {percent}%";
            heatStatusText.color = color;
        }
    }

    private void OnDisable()
    {
        if (overheat != null)
            overheat.HeatChanged -= OnHeatChanged;

        overheat = null;
    }
}
