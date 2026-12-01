// 职责：管理资源（通用水/材料/资金/洁净水/武器化水/待售水）、每日重置与空投、净水转化、水的分配
// 依赖：GameManager / GameBalance、UpgradeManager、Region
// 调用者：HudView、BasePanel、RegionPanel、PipeManager、DefenseTurret、SettlementCalculator
using UnityEngine;

[DefaultExecutionOrder(-50)]
public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("当前资源（运行时数值，便于调试查看）")]
    [Tooltip("通用水（每日限量，每天刷新）")] public float generalWater;
    [Tooltip("材料")] public float materials;
    [Tooltip("资金")] public float money;
    [Tooltip("洁净水库存（待分配）")] public float cleanWater;
    [Tooltip("武器化水库存（夜晚水弹消耗）")] public float weaponWater;
    [Tooltip("囤积待售的水（结算时出售）")] public float pendingSaleWater;

    [Header("当日统计")]
    [Tooltip("今日饮用供水总量")] public float drinkSuppliedToday;
    [Tooltip("今日击杀僵尸数")] public int zombiesKilledToday;

    void Awake()
    {
        Instance = this;
        var b = GameManager.Instance.Balance;
        materials = b.startMaterials;
        money = b.startMoney;
        cleanWater = b.startCleanWater;
    }

    GameBalance B => GameManager.Instance.Balance;

    /// <summary>每天开始：刷新通用水限量、发放空投、清零当日统计。</summary>
    public void BeginDay(int day)
    {
        generalWater = B.dailyGeneralWater + B.airdropWaterPerDay * (day - 1);
        if (day >= 2)
        {
            float drop = B.airdropMaterials + B.airdropMaterialsGrowth * (day - 2);
            materials += drop;
            HudView.Toast($"第 {day} 天空投：通用水限量 {generalWater:0}，材料 +{drop:0}");
        }
        drinkSuppliedToday = 0f;
        zombiesKilledToday = 0;
    }

    // ---------------- 材料 / 资金 ----------------

    public bool TrySpendMaterials(float amount)
    {
        if (materials + 0.0001f < amount) return false;
        materials = Mathf.Max(0f, materials - amount);
        return true;
    }

    public void AddMaterials(float amount) { materials += amount; }
    public void AddMoney(float amount) { money += amount; }

    public bool TrySpendMoney(float amount)
    {
        if (money + 0.0001f < amount) return false;
        money -= amount;
        return true;
    }

    // ---------------- 净水 ----------------

    public float PurifyMaterialCost(float generalAmount) => generalAmount * B.purifyMaterialCost;
    public float PurifyOutput(float generalAmount) => generalAmount * UpgradeManager.Instance.PurifyYield;

    /// <summary>把通用水 + 材料转化为洁净水。返回提示文字。</summary>
    public string Purify(float generalAmount)
    {
        generalAmount = Mathf.Min(generalAmount, generalWater);
        if (generalAmount <= 0f) return "通用水不足";
        float cost = PurifyMaterialCost(generalAmount);
        if (materials + 0.0001f < cost) return $"材料不足（需要 {cost:0.0}）";
        generalWater -= generalAmount;
        materials -= cost;
        cleanWater += PurifyOutput(generalAmount);
        FeedbackManager.PlayPipe();
        return $"净化 {generalAmount:0.#} 通用水 → 洁净水 +{PurifyOutput(generalAmount):0.0}";
    }

    // ---------------- 分配 ----------------

    /// <summary>把洁净水分配给地区：饮用 / 囤积待售 / 武器化。返回提示文字。</summary>
    public string Allocate(Region region, int drink, int sell, int weapon)
    {
        if (region == null || !region.IsConnected) return "该地区未连通，无法分配";
        float total = drink + sell + weapon;
        if (total <= 0f) return "请先设置分配数量";
        if (total > cleanWater + 0.0001f) return "洁净水不足";

        float usedDrink = region.AddDrinkWater(drink);
        float spent = usedDrink + sell + weapon;
        cleanWater = Mathf.Max(0f, cleanWater - spent);
        pendingSaleWater += sell;
        weaponWater += weapon;
        drinkSuppliedToday += usedDrink;
        return $"已分配：饮用 {usedDrink:0.#}，待售 {sell}，武器化 {weapon}";
    }

    public bool TryConsumeWeaponWater(float amount)
    {
        if (weaponWater + 0.0001f < amount) return false;
        weaponWater -= amount;
        return true;
    }
}
