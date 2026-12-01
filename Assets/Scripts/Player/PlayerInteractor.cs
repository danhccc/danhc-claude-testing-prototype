// 职责：玩家交互——检测附近的水源/地区/基地，响应 E（交互）与 R（拆管），生成底部提示文字
// 依赖：WaterSource、Region、BaseStation、PipeManager、UIManager、GameManager
// 调用者：挂在玩家物体上，自动运行
using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    public static PlayerInteractor Instance { get; private set; }

    /// <summary>当前底部提示（HudView 显示）。</summary>
    public string CurrentPrompt { get; private set; } = "";

    enum Kind { None, Source, Region, Base }
    Kind nearKind;
    WaterSource nearSource;
    Region nearRegion;

    void Awake() { Instance = this; }

    static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

    void Update()
    {
        var gm = GameManager.Instance;
        CurrentPrompt = "";
        if (gm.Phase != GamePhase.Day && gm.Phase != GamePhase.Night) return;
        if (UIManager.Instance.BlocksInput) return;

        var pipes = PipeManager.Instance;
        FindNearest(pipes.IsLaying);

        if (Input.GetKeyDown(KeyCode.R)) pipes.RemoveLast();

        if (pipes.IsLaying)
        {
            CurrentPrompt = $"铺管中｜剩余材料 {ResourceManager.Instance.materials:0}｜R 拆除末段";
            if (nearKind == Kind.Region)
            {
                CurrentPrompt = $"按 E 把水管接入 {nearRegion.regionName}";
                if (Input.GetKeyDown(KeyCode.E)) pipes.TryFinish(nearRegion);
            }
            return;
        }

        switch (nearKind)
        {
            case Kind.Source:
                CurrentPrompt = "按 E 从水源开始铺管";
                if (Input.GetKeyDown(KeyCode.E)) pipes.BeginLaying(nearSource);
                break;
            case Kind.Region:
                CurrentPrompt = $"按 E 查看 / 分配：{nearRegion.regionName}";
                if (Input.GetKeyDown(KeyCode.E)) UIManager.Instance.OpenRegion(nearRegion);
                break;
            case Kind.Base:
                CurrentPrompt = "按 E 打开净水站 / 升级";
                if (Input.GetKeyDown(KeyCode.E)) UIManager.Instance.OpenBase();
                break;
        }
    }

    /// <summary>找出范围内"最近"的可交互物（按 距离-半径 排序）。铺管中只考虑地区。</summary>
    void FindNearest(bool regionsOnly)
    {
        nearKind = Kind.None; nearSource = null; nearRegion = null;
        float best = 0f; // 小于 0 表示在范围内
        Vector3 me = transform.position;

        foreach (var r in Region.All)
        {
            float v = Flat(me, r.transform.position) - r.interactRadius;
            if (v < best) { best = v; nearKind = Kind.Region; nearRegion = r; }
        }
        if (regionsOnly) return;
        foreach (var s in WaterSource.All)
        {
            float v = Flat(me, s.transform.position) - s.interactRadius;
            if (v < best) { best = v; nearKind = Kind.Source; nearSource = s; nearRegion = null; }
        }
        foreach (var bs in BaseStation.All)
        {
            float v = Flat(me, bs.transform.position) - bs.interactRadius;
            if (v < best) { best = v; nearKind = Kind.Base; nearSource = null; nearRegion = null; }
        }
    }
}
