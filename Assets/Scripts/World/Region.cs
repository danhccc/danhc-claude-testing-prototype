// 职责：地区（中枢楼）——需水量、拯救进度、状态、颜色变化、拯救完成高亮圈、沦陷
// 依赖：GameManager / GameBalance、MaterialFactory、WorldLabel
// 调用者：PipeManager（连通）、ResourceManager（供水）、Zombie（侵蚀）、SettlementCalculator、UI
using System.Collections.Generic;
using UnityEngine;

public enum RegionType { Residential, Defense }
public enum RegionState { Disconnected, Connected, Saved, Fallen }

[RequireComponent(typeof(WorldLabel))]
public class Region : MonoBehaviour
{
    public static readonly List<Region> All = new List<Region>();

    [Header("基本信息")]
    [Tooltip("地区名称")] public string regionName = "地区";
    [Tooltip("地区类型：居民区 / 防御区")] public RegionType regionType = RegionType.Residential;
    [Tooltip("在 GameBalance.regionDailyDemand 中的序号；-1 表示使用下面的手填需水量")] public int balanceIndex = -1;
    [Tooltip("每日需水量（若 balanceIndex 有效，运行时会被 GameBalance 覆盖）")] public float dailyWaterDemand = 30f;

    [Header("运行状态（可在 Inspector 手动改进度来测试颜色）")]
    [Tooltip("拯救进度 0~100")] [Range(0f, 100f)] public float progress = 0f;
    [Tooltip("当前状态（由程序根据连通/进度/沦陷自动更新）")] public RegionState state = RegionState.Disconnected;
    [Tooltip("是否已被水管连通")] public bool pipeConnected = false;
    [Tooltip("是否已沦陷")] public bool fallen = false;

    [Header("交互")]
    [Tooltip("玩家与地区中心多近时可交互 / 接管")] public float interactRadius = 7f;

    Renderer rend;
    Material mat;
    GameObject disc;
    float zeroErodeTime;
    WorldLabel label;

    public bool IsConnected => pipeConnected && !fallen;
    public float RemainingNeed => Mathf.Max(0f, (100f - progress) / 100f * dailyWaterDemand);

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        rend = GetComponent<Renderer>();
        mat = rend.material; // 实例化，避免互相影响
        label = GetComponent<WorldLabel>();
        label.dynamicText = BuildLabel;
    }

    void Start()
    {
        var b = GameManager.Instance.Balance;
        if (balanceIndex >= 0 && balanceIndex < b.regionDailyDemand.Length)
            dailyWaterDemand = b.regionDailyDemand[balanceIndex];
        RefreshState();
        ApplyColor();
    }

    void Update()
    {
        RefreshState();
        ApplyColor();
        UpdateHighlight();
    }

    void RefreshState()
    {
        if (fallen) state = RegionState.Fallen;
        else if (!pipeConnected) state = RegionState.Disconnected;
        else if (progress >= 100f) state = RegionState.Saved;
        else state = RegionState.Connected;
    }

    void ApplyColor()
    {
        var b = GameManager.Instance.Balance;
        Color c = state == RegionState.Fallen ? b.fallenColor : b.ColorForProgress(progress);
        MaterialFactory.SetColor(mat, c);
    }

    void UpdateHighlight()
    {
        var b = GameManager.Instance.Balance;
        bool show = state == RegionState.Saved;
        if (show && disc == null) CreateDisc();
        if (disc != null)
        {
            if (disc.activeSelf != show) disc.SetActive(show);
            float d = b.highlightRadius * 2f;
            disc.transform.localScale = new Vector3(d, 0.02f, d);
            disc.transform.position = new Vector3(transform.position.x, 0.06f, transform.position.z);
        }
    }

    void CreateDisc()
    {
        disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = $"Highlight_{regionName}";
        Destroy(disc.GetComponent<Collider>());
        disc.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Transparent(GameManager.Instance.Balance.highlightColor);
    }

    string BuildLabel()
    {
        string st;
        switch (state)
        {
            case RegionState.Disconnected: st = "未连通"; break;
            case RegionState.Connected: st = "已连通"; break;
            case RegionState.Saved: st = "拯救完成"; break;
            default: st = "沦陷"; break;
        }
        return $"{regionName}\n进度 {progress:0}% · {st}";
    }

    // ---------------- 对外接口 ----------------

    public void SetConnected(bool connected)
    {
        pipeConnected = connected;
        RefreshState();
    }

    /// <summary>饮用供水：返回实际用掉的水量（不会超过补满所需）。</summary>
    public float AddDrinkWater(float amount)
    {
        if (!IsConnected || amount <= 0f || dailyWaterDemand <= 0f) return 0f;
        float used = Mathf.Min(amount, RemainingNeed);
        progress = Mathf.Min(100f, progress + used / dailyWaterDemand * 100f);
        RefreshState();
        return used;
    }

    /// <summary>被僵尸侵蚀。amount 为本帧要减少的进度点数。</summary>
    public void Erode(float amount, float dt)
    {
        if (fallen) return;
        progress = Mathf.Max(0f, progress - amount);
        if (progress <= 0f)
        {
            zeroErodeTime += dt;
            if (zeroErodeTime >= GameManager.Instance.Balance.fallenGraceSeconds) Collapse();
        }
    }

    void Collapse()
    {
        fallen = true;
        progress = 0f;
        RefreshState();
        Debug.Log($"[Region] {regionName} 沦陷");
        GameManager.Instance.NotifyRegionFallen();
    }

    /// <summary>夜晚结束的自然变化：已连通消耗进度，未连通缓慢衰减。</summary>
    public void ApplyNightEnd()
    {
        if (fallen) return;
        var b = GameManager.Instance.Balance;
        float loss = pipeConnected ? b.connectedDrainPerNight : b.disconnectedDecayPerNight;
        progress = Mathf.Max(0f, progress - loss);
        RefreshState();
    }

    public void ResetDailyState() { zeroErodeTime = 0f; }

    /// <summary>为僵尸选择目标：优先最近的已连通地区，否则最近的未沦陷地区。</summary>
    public static Region FindTargetFor(Vector3 from)
    {
        Region best = null; float bestD = float.MaxValue;
        foreach (var r in All)
        {
            if (!r.IsConnected) continue;
            float d = Flat(from, r.transform.position);
            if (d < bestD) { bestD = d; best = r; }
        }
        if (best != null) return best;
        foreach (var r in All)
        {
            if (r.fallen) continue;
            float d = Flat(from, r.transform.position);
            if (d < bestD) { bestD = d; best = r; }
        }
        return best;
    }

    static float Flat(Vector3 a, Vector3 b)
    {
        a.y = 0; b.y = 0; return Vector3.Distance(a, b);
    }
}
