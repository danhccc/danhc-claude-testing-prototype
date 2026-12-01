// 职责：管理当前打开的面板（地区/基地/结算/结束），并在面板打开时锁定玩家输入
// 依赖：GameManager
// 调用者：PlayerInteractor 打开面板；各 Panel 读取状态；GameManager 阶段变化时自动切换
using UnityEngine;

public enum PanelType { None, Region, Base, Settlement, GameOver, Victory }

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public PanelType Current { get; private set; } = PanelType.None;
    public Region SelectedRegion { get; private set; }
    /// <summary>每次打开面板自增，面板据此重置内部临时状态。</summary>
    public int OpenVersion { get; private set; }

    public bool BlocksInput => Current != PanelType.None;

    void Awake() { Instance = this; }

    void Start()
    {
        GameManager.Instance.OnPhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnPhaseChanged -= OnPhaseChanged;
    }

    void OnPhaseChanged(GamePhase p)
    {
        switch (p)
        {
            case GamePhase.Settlement: Open(PanelType.Settlement); break;
            case GamePhase.GameOver: Open(PanelType.GameOver); break;
            case GamePhase.Victory: Open(PanelType.Victory); break;
            default:
                // 回到白天/夜晚时，关闭结算类面板
                if (Current == PanelType.Settlement || Current == PanelType.GameOver || Current == PanelType.Victory)
                    Close();
                break;
        }
    }

    void Update()
    {
        if ((Current == PanelType.Region || Current == PanelType.Base) && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    public void OpenRegion(Region r) { SelectedRegion = r; Open(PanelType.Region); }
    public void OpenBase() { Open(PanelType.Base); }

    void Open(PanelType t)
    {
        Current = t;
        OpenVersion++;
    }

    public void Close()
    {
        Current = PanelType.None;
        SelectedRegion = null;
    }
}
