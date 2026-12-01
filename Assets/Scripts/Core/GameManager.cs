// 职责：全局游戏状态机（白天/夜晚/结算/失败/通关）、天数、阶段计时
// 依赖：GameBalance、ResourceManager、SettlementCalculator
// 调用者：几乎所有系统读取状态；UI 按钮调用 ContinueAfterSettlement / Restart
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GamePhase { Day, Night, Settlement, GameOver, Victory }

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Tooltip("游戏数值总表（必须指定）")] public GameBalance balance;
    public GameBalance Balance => balance;

    public GamePhase Phase { get; private set; } = GamePhase.Day;
    public int CurrentDay { get; private set; } = 1;
    public float PhaseTimeLeft { get; private set; }
    public SettlementReport LastReport { get; private set; }
    /// <summary>整局累计收入（出售 + 居民区收益）。</summary>
    public float TotalIncome { get; private set; }

    public event Action<GamePhase> OnPhaseChanged;
    public event Action<int> OnDayStarted;
    public event Action OnNightStarted;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Time.timeScale = 1f;
        if (balance == null) Debug.LogError("[GameManager] 未指定 GameBalance 数值表！");
    }

    void Start()
    {
        StartDay(1);
    }

    void Update()
    {
        if (balance.enableDebugKeys && Input.GetKeyDown(KeyCode.T)) DebugToggle();

        if (Phase == GamePhase.Day || Phase == GamePhase.Night)
        {
            PhaseTimeLeft -= Time.deltaTime;
            if (PhaseTimeLeft <= 0f)
            {
                if (Phase == GamePhase.Day) StartNight(); else EndNight();
            }
        }
    }

    void DebugToggle()
    {
        if (Phase == GamePhase.Day) StartNight();
        else if (Phase == GamePhase.Night) EndNight();
    }

    public void StartDay(int day)
    {
        CurrentDay = day;
        ResourceManager.Instance.BeginDay(day);
        foreach (var r in Region.All) r.ResetDailyState();
        SetPhase(GamePhase.Day, balance.dayDuration);
        OnDayStarted?.Invoke(day);
    }

    public void StartNight()
    {
        SetPhase(GamePhase.Night, balance.nightDuration);
        OnNightStarted?.Invoke();
    }

    public void EndNight()
    {
        LastReport = SettlementCalculator.Run(CurrentDay);
        TotalIncome += LastReport.TotalIncome;
        if (LastReport.allFallen) SetPhase(GamePhase.GameOver, 0f);
        else SetPhase(GamePhase.Settlement, 0f);
    }

    /// <summary>结算面板点击"继续"：进入下一天或通关。</summary>
    public void ContinueAfterSettlement()
    {
        if (Phase != GamePhase.Settlement) return;
        if (CurrentDay >= balance.surviveDays) SetPhase(GamePhase.Victory, 0f);
        else StartDay(CurrentDay + 1);
    }

    /// <summary>地区沦陷时调用；若全部沦陷则立即失败。</summary>
    public void NotifyRegionFallen()
    {
        if (Phase != GamePhase.Day && Phase != GamePhase.Night) return;
        foreach (var r in Region.All) if (r.state != RegionState.Fallen) return;
        LastReport = SettlementCalculator.Run(CurrentDay);
        TotalIncome += LastReport.TotalIncome;
        SetPhase(GamePhase.GameOver, 0f);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        var s = SceneManager.GetActiveScene();
        SceneManager.LoadScene(s.buildIndex >= 0 ? s.buildIndex : 0);
    }

    void SetPhase(GamePhase next, float duration)
    {
        Debug.Log($"[GameManager] 状态切换: {PhaseName(Phase)} → {PhaseName(next)}（第 {CurrentDay} 天）");
        Phase = next;
        PhaseTimeLeft = duration;
        OnPhaseChanged?.Invoke(next);
    }

    public static string PhaseName(GamePhase p)
    {
        switch (p)
        {
            case GamePhase.Day: return "白天";
            case GamePhase.Night: return "夜晚";
            case GamePhase.Settlement: return "结算";
            case GamePhase.GameOver: return "游戏结束";
            default: return "通关";
        }
    }
}
