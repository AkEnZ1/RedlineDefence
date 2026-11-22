
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum GamePhase
{
    Preparation,
    Combat,
    Result
}

public sealed class GameFlowManager : MonoBehaviour
{
    [Header("Gameplay Systems")]
    [SerializeField] private BuildingManager buildingManager;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private CoreHealth coreHealth;

    [Header("Phase UI")]
    [SerializeField] private GameObject preparationRoot;
    [SerializeField] private GameObject resultRoot;

    [SerializeField] private Button beginCombatButton;
    [SerializeField] private Button returnToPreparationButton;

    [Header("Optional Text")]
    [SerializeField] private TMP_Text phaseStatusText;
    [SerializeField] private TMP_Text resultMessageText;

    public GamePhase CurrentPhase { get; private set; }
        = GamePhase.Preparation;

    public event Action<GamePhase> PhaseChanged;

    private void Awake()
    {
        if (buildingManager == null)
            buildingManager = FindObjectOfType<BuildingManager>();

        if (waveManager == null)
            waveManager = FindObjectOfType<WaveManager>();

        if (coreHealth == null)
            coreHealth = FindObjectOfType<CoreHealth>();
    }

    private void OnEnable()
    {
        if (waveManager != null)
        {
            waveManager.AllWavesCompleted += HandleWavesCompleted;
            waveManager.WaveRunFailed += HandleWaveRunFailed;
        }

        if (coreHealth != null)
            coreHealth.CoreDestroyed += HandleCoreDestroyed;

        if (beginCombatButton != null)
            beginCombatButton.onClick.AddListener(BeginCombat);

        if (returnToPreparationButton != null)
        {
            returnToPreparationButton.onClick.AddListener(
                ReturnToPreparation
            );
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (coreHealth != null)
        {
            coreHealth.ResetHealth();
        }
        else
        {
            Debug.LogWarning(
                "[GameFlowManager] CoreHealth не найден. " +
                "Поражение при уничтожении ядра не будет обрабатываться."
            );
        }

        if (waveManager == null)
        {
            Debug.LogError(
                "[GameFlowManager] WaveManager не назначен. " +
                "Бой не сможет запуститься."
            );
        }
        else
        {
            waveManager.PrepareForNewRun();
        }

        ApplyPhase(GamePhase.Preparation);
    }

    private void OnDisable()
    {
        if (waveManager != null)
        {
            waveManager.AllWavesCompleted -= HandleWavesCompleted;
            waveManager.WaveRunFailed -= HandleWaveRunFailed;
        }

        if (coreHealth != null)
            coreHealth.CoreDestroyed -= HandleCoreDestroyed;

        if (beginCombatButton != null)
            beginCombatButton.onClick.RemoveListener(BeginCombat);

        if (returnToPreparationButton != null)
        {
            returnToPreparationButton.onClick.RemoveListener(
                ReturnToPreparation
            );
        }
    }

    /// <summary>
    /// Запускает бой, если текущая фаза — подготовка
    /// и WaveManager настроен корректно.
    /// </summary>
    public void BeginCombat()
    {
        if (CurrentPhase != GamePhase.Preparation)
            return;

        if (waveManager == null)
        {
            Debug.LogError(
                "[GameFlowManager] Нельзя начать бой: " +
                "WaveManager отсутствует."
            );

            return;
        }

        if (!waveManager.CanStart(out string reason))
        {
            Debug.LogWarning(
                $"[GameFlowManager] Нельзя начать бой: {reason}"
            );

            return;
        }

        ApplyPhase(GamePhase.Combat);

        if (!waveManager.BeginWaves())
        {
            Debug.LogError(
                "[GameFlowManager] Волны не запустились. " +
                "Возвращаемся к подготовке."
            );

            ApplyPhase(GamePhase.Preparation);
        }
    }

    /// <summary>
    /// Возвращает игру к фазе подготовки.
    /// </summary>
    public void ReturnToPreparation()
    {
        if (CurrentPhase != GamePhase.Result)
            return;

        // Сначала возвращаем игровое время.
        Time.timeScale = 1f;

        // Восстанавливаем ядро.
        if (coreHealth != null)
            coreHealth.ResetHealth();

        // Сбрасываем счётчики и удаляем оставшихся врагов.
        if (waveManager != null)
            waveManager.PrepareForNewRun();

        if (resultMessageText != null)
            resultMessageText.text = string.Empty;

        ApplyPhase(GamePhase.Preparation);
    }

    private void HandleWavesCompleted()
    {
        if (CurrentPhase != GamePhase.Combat)
            return;

        if (resultMessageText != null)
        {
            resultMessageText.text =
                "ВСЕ ВОЛНЫ ОТРАЖЕНЫ\n\n" +
                "Оборона завершила испытание.";
        }

        ApplyPhase(GamePhase.Result);
    }

    private void HandleWaveRunFailed(string reason)
    {
        if (CurrentPhase != GamePhase.Combat)
            return;

        if (waveManager != null)
            waveManager.StopWaves();

        if (resultMessageText != null)
        {
            resultMessageText.text =
                "ОШИБКА ВОЛНЫ\n\n" + reason;
        }

        ApplyPhase(GamePhase.Result);
    }

    private void HandleCoreDestroyed()
    {
        if (CurrentPhase != GamePhase.Combat)
            return;

        Debug.Log(
            "[GameFlowManager] Зафиксировано поражение."
        );

        // Останавливаем генерацию врагов и удаляем оставшихся.
        if (waveManager != null)
            waveManager.StopWaves();

        if (resultMessageText != null)
        {
            resultMessageText.text =
                "ЯДРО УНИЧТОЖЕНО\n\n" +
                "Оборона потерпела поражение.";
        }

        ApplyPhase(GamePhase.Result);

        // Останавливаем игровое время после перехода в Result.
        Time.timeScale = 0f;
    }

    private void ApplyPhase(GamePhase newPhase)
    {
        CurrentPhase = newPhase;

        bool isPreparation =
            newPhase == GamePhase.Preparation;

        bool isResult =
            newPhase == GamePhase.Result;

        // Отменяем размещение и блокируем строительство
        // за пределами фазы подготовки.
        if (buildingManager != null)
        {
            buildingManager.CancelPlacement();
            buildingManager.enabled = isPreparation;
        }

        if (preparationRoot != null)
            preparationRoot.SetActive(isPreparation);

        if (resultRoot != null)
            resultRoot.SetActive(isResult);

        if (beginCombatButton != null)
        {
            beginCombatButton.gameObject.SetActive(isPreparation);
        }

        if (returnToPreparationButton != null)
        {
            returnToPreparationButton.gameObject.SetActive(isResult);
        }

        if (phaseStatusText != null)
        {
            switch (newPhase)
            {
                case GamePhase.Preparation:
                    phaseStatusText.text = "ПОДГОТОВКА";
                    break;

                case GamePhase.Combat:
                    phaseStatusText.text = "БОЙ";
                    break;

                case GamePhase.Result:
                    phaseStatusText.text = "РЕЗУЛЬТАТ";
                    break;
            }
        }

        Debug.Log($"[GameFlowManager] Фаза: {newPhase}");

        PhaseChanged?.Invoke(newPhase);
    }
}
