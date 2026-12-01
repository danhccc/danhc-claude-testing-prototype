// 职责：铺管系统——从水源沿玩家路径铺蓝色管线、接通地区、拆除末段并返还材料、拆管连锁断开地区
// 依赖：GameBalance、ResourceManager、UpgradeManager、Region、WaterSource、PlayerController、HudView(提示)
// 调用者：PlayerInteractor（E / R 操作）
using System.Collections.Generic;
using UnityEngine;

public class PipeLine
{
    public List<Vector3> points = new List<Vector3>();
    public List<Transform> segments = new List<Transform>();
    public List<float> costs = new List<float>();
    public Region target;
    public Transform root;
}

public class PipeManager : MonoBehaviour
{
    public static PipeManager Instance { get; private set; }

    readonly List<PipeLine> lines = new List<PipeLine>();
    PipeLine current;
    Transform pipesRoot;
    float lastWarnTime = -10f;

    public bool IsLaying => current != null;
    public int SegmentCount { get { int n = 0; foreach (var l in lines) n += l.segments.Count; return n; } }

    void Awake()
    {
        Instance = this;
        pipesRoot = new GameObject("Pipes").transform;
    }

    GameBalance B => GameManager.Instance.Balance;

    /// <summary>当前每单位长度的材料消耗（含管线效率升级）。</summary>
    public float CostPerUnit => B.pipeMaterialPerUnit * UpgradeManager.Instance.PipeCostMultiplier;

    Vector3 Flat(Vector3 p) => new Vector3(p.x, B.pipeHeight, p.z);

    // ---------------- 铺设 ----------------

    public bool BeginLaying(WaterSource source)
    {
        if (current != null) return false;
        current = new PipeLine { root = new GameObject("PipeLine").transform };
        current.root.SetParent(pipesRoot);
        current.points.Add(Flat(source.transform.position));
        lines.Add(current);
        HudView.Toast("开始铺管：沿路径走向地区，靠近后按 E 接通（R 拆除末段）");
        FeedbackManager.PlayPipe();
        return true;
    }

    void Update()
    {
        if (current == null || PlayerController.Instance == null) return;
        var gm = GameManager.Instance;
        if (gm.Phase != GamePhase.Day && gm.Phase != GamePhase.Night) return;

        Vector3 p = Flat(PlayerController.Instance.transform.position);
        Vector3 last = current.points[current.points.Count - 1];
        float d = Vector3.Distance(last, p);
        if (d < B.pipeSegmentStep) return;
        if (d > B.pipeSegmentStep * B.pipeMaxGapMultiplier)
        {
            Warn("离管线末端太远，请回到管线末端继续铺设");
            return;
        }
        TryAddSegment(p);
    }

    bool TryAddSegment(Vector3 to)
    {
        Vector3 from = current.points[current.points.Count - 1];
        float d = Vector3.Distance(from, to);
        float cost = d * CostPerUnit;
        if (!ResourceManager.Instance.TrySpendMaterials(cost))
        {
            Warn($"材料不足，无法继续铺设（需要 {cost:0.0}）");
            return false;
        }
        var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seg.name = "PipeSegment";
        Destroy(seg.GetComponent<Collider>());
        seg.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Opaque(new Color(0.2f, 0.55f, 1f));
        var t = seg.transform;
        t.SetParent(current.root);
        t.position = (from + to) * 0.5f;
        t.rotation = Quaternion.LookRotation(to - from);
        t.localScale = new Vector3(B.pipeWidth, B.pipeWidth, d + 0.05f);
        current.points.Add(to);
        current.segments.Add(t);
        current.costs.Add(cost);
        return true;
    }

    // ---------------- 接通 ----------------

    /// <summary>在地区附近按 E：把管线接到地区。</summary>
    public bool TryFinish(Region region)
    {
        if (current == null) return false;
        foreach (var l in lines)
            if (l != current && l.target == region) { HudView.Toast($"{region.regionName} 已经连通了"); return false; }
        if (region.fallen) { HudView.Toast("该地区已沦陷"); return false; }

        // 把末端补到玩家位置（玩家已在地区交互范围内）
        Vector3 p = Flat(PlayerController.Instance.transform.position);
        Vector3 last = current.points[current.points.Count - 1];
        if (Vector3.Distance(last, p) > 0.3f)
        {
            if (!TryAddSegment(p)) return false;
        }

        current.target = region;
        region.SetConnected(true);
        current = null;
        HudView.Toast($"{region.regionName} 已连通水源！");
        FeedbackManager.PlayPipe();
        return true;
    }

    // ---------------- 拆除 ----------------

    /// <summary>拆除最近一段管线，返还部分材料；若因此断开地区，则该地区变为未连通。</summary>
    public void RemoveLast()
    {
        PipeLine line = current != null ? current : (lines.Count > 0 ? lines[lines.Count - 1] : null);
        if (line == null) { HudView.Toast("没有可拆除的管线"); return; }

        if (line.segments.Count == 0)
        {
            // 只剩起点：取消这条管线
            lines.Remove(line);
            Destroy(line.root.gameObject);
            if (current == line) current = null;
            HudView.Toast("已取消铺管");
            return;
        }

        int i = line.segments.Count - 1;
        Destroy(line.segments[i].gameObject);
        float refund = line.costs[i] * B.pipeRefundRatio;
        ResourceManager.Instance.AddMaterials(refund);
        line.segments.RemoveAt(i);
        line.costs.RemoveAt(i);
        line.points.RemoveAt(line.points.Count - 1);

        if (line.target != null)
        {
            string name = line.target.regionName;
            line.target.SetConnected(false);
            line.target = null;
            HudView.Toast($"拆除末段，返还 {refund:0.0} 材料。{name} 已断开水源！");
        }
        else HudView.Toast($"拆除末段，返还 {refund:0.0} 材料");
        current = line; // 拆除后回到"可继续铺设"的状态
        FeedbackManager.PlayPipe();
    }

    void Warn(string msg)
    {
        if (Time.time - lastWarnTime < 2f) return;
        lastWarnTime = Time.time;
        HudView.Toast(msg);
    }
}
