// 职责：管理三个升级项（管线效率/净水效率/防线强度）的等级、购买与效果换算
// 依赖：GameBalance、ResourceManager
// 调用者：BasePanel（购买）、PipeManager / ResourceManager / DefenseTurret（读取效果）
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    readonly int[] levels = new int[3];

    void Awake() { Instance = this; }

    GameBalance B => GameManager.Instance.Balance;

    public int GetLevel(UpgradeType t) => levels[(int)t];
    public int MaxLevel(UpgradeType t) => B.GetUpgrade(t).costs.Length;
    public bool IsMax(UpgradeType t) => GetLevel(t) >= MaxLevel(t);
    public int NextCost(UpgradeType t) => IsMax(t) ? 0 : B.GetUpgrade(t).costs[GetLevel(t)];

    public string TryBuy(UpgradeType t)
    {
        if (IsMax(t)) return "已达最高等级";
        int cost = NextCost(t);
        if (!ResourceManager.Instance.TrySpendMoney(cost)) return $"资金不足（需要 {cost}）";
        levels[(int)t]++;
        return $"{B.GetUpgrade(t).displayName} 升到 {GetLevel(t)} 级";
    }

    // ---------------- 效果 ----------------

    /// <summary>铺管材料消耗倍率（<1 表示更省）。</summary>
    public float PipeCostMultiplier => Mathf.Max(0.2f, 1f - GetLevel(UpgradeType.Pipe) * B.pipeUpgrade.effectPerLevel);
    /// <summary>净水转化率。</summary>
    public float PurifyYield => B.purifyYield + GetLevel(UpgradeType.Purify) * B.purifyUpgrade.effectPerLevel;
    /// <summary>炮台射击间隔倍率（<1 表示更快）。</summary>
    public float FireIntervalMultiplier => Mathf.Max(0.25f, 1f - GetLevel(UpgradeType.Defense) * B.defenseUpgrade.effectPerLevel);
    public int DefenseLevel => GetLevel(UpgradeType.Defense);
}
