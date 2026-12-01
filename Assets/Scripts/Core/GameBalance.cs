// 职责：游戏数值总表（ScriptableObject），全部可调数值集中在此，禁止在代码里写死
// 依赖：无
// 调用者：几乎所有系统，通过 GameManager.Instance.Balance 读取
using UnityEngine;

/// <summary>升级项类型。</summary>
public enum UpgradeType { Pipe, Purify, Defense }

/// <summary>单个升级项的配置。</summary>
[System.Serializable]
public class UpgradeConfig
{
    [Tooltip("升级项显示名称")] public string displayName = "升级";
    [Tooltip("每一级的价格（数组长度 = 最高等级）")] public int[] costs = { 40, 80, 120 };
    [Tooltip("每升一级带来的效果数值（含义见各升级项说明）")] public float effectPerLevel = 0.15f;
}

[CreateAssetMenu(fileName = "GameBalance", menuName = "末日水管工/GameBalance 数值总表")]
public class GameBalance : ScriptableObject
{
    [Header("时间与流程")]
    [Tooltip("白天时长（秒）")] public float dayDuration = 90f;
    [Tooltip("夜晚时长（秒）")] public float nightDuration = 60f;
    [Tooltip("通关所需存活天数")] public int surviveDays = 5;
    [Tooltip("启用调试键（T：白天→夜晚→结算）")] public bool enableDebugKeys = true;

    [Header("玩家与相机")]
    [Tooltip("玩家移动速度（米/秒）")] public float playerMoveSpeed = 8f;
    [Tooltip("地图半边长（玩家与僵尸出生点的边界）")] public float mapHalfSize = 38f;
    [Tooltip("相机相对玩家的高度")] public float cameraHeight = 28f;
    [Tooltip("相机相对玩家的后退距离（高度=后退距离时俯角为 45°）")] public float cameraBackDistance = 28f;
    [Tooltip("相机视野角度（小 FOV 有近似正交的观感）")] public float cameraFov = 40f;
    [Tooltip("相机跟随平滑系数（越大越跟手）")] public float cameraFollowSmooth = 6f;

    [Header("地区")]
    [Tooltip("各地区每日需水量（按地区序号 0,1,2…）")] public float[] regionDailyDemand = { 30f, 40f, 25f };
    [Tooltip("进度达到该值变为黄色（0~33% 红）")] public float yellowThreshold = 34f;
    [Tooltip("进度达到该值变为草绿（34%~99% 黄）")] public float greenThreshold = 100f;
    [Tooltip("红色（低进度）")] public Color progressRed = new Color(0.9f, 0.15f, 0.15f);
    [Tooltip("黄色（中进度）")] public Color progressYellow = new Color(0.95f, 0.85f, 0.15f);
    [Tooltip("草绿色（拯救完成）")] public Color progressGreen = new Color(0.35f, 0.8f, 0.2f);
    [Tooltip("沦陷颜色（暗紫）")] public Color fallenColor = new Color(0.25f, 0.05f, 0.35f);
    [Tooltip("拯救完成时高亮圆盘半径")] public float highlightRadius = 8f;
    [Tooltip("拯救完成高亮圆盘颜色（半透明）")] public Color highlightColor = new Color(0.6f, 1f, 0.5f, 0.35f);
    [Tooltip("进度为 0 后持续被侵蚀多少秒即沦陷")] public float fallenGraceSeconds = 3f;
    [Tooltip("已连通地区每晚结束自然下降的进度点数（人口消耗）")] public float connectedDrainPerNight = 12f;
    [Tooltip("未连通地区每晚结束自然衰减的进度点数")] public float disconnectedDecayPerNight = 8f;
    [Tooltip("结算时进度低于该值的地区会给出危险警告")] public float dangerThreshold = 34f;
    [Tooltip("拯救完成的居民区每晚结算额外提供的资金")] public float savedResidentialIncome = 10f;
    [Tooltip("拯救完成的防御区使炮台射速提升的比例（0.2 = 快 20%）")] public float savedDefenseFireBonus = 0.2f;

    [Header("铺管")]
    [Tooltip("每单位长度消耗的材料")] public float pipeMaterialPerUnit = 1f;
    [Tooltip("管线采样步长（每隔多远生成一段管线）")] public float pipeSegmentStep = 1.5f;
    [Tooltip("水管粗细")] public float pipeWidth = 0.4f;
    [Tooltip("水管离地高度")] public float pipeHeight = 0.3f;
    [Tooltip("拆管返还材料比例（0.5 = 返还 50%）")] public float pipeRefundRatio = 0.5f;
    [Tooltip("玩家离管线末端超过 步长×此倍数 时不再延伸（需回到末端）")] public float pipeMaxGapMultiplier = 4f;

    [Header("资源与净水")]
    [Tooltip("开局材料")] public float startMaterials = 150f;
    [Tooltip("开局资金")] public float startMoney = 0f;
    [Tooltip("开局洁净水")] public float startCleanWater = 0f;
    [Tooltip("第 1 天的每日通用水限量")] public float dailyGeneralWater = 60f;
    [Tooltip("空投：每过一天通用水限量增加多少")] public float airdropWaterPerDay = 5f;
    [Tooltip("空投：第 2 天空投材料数量")] public float airdropMaterials = 25f;
    [Tooltip("空投：之后每天空投材料增量")] public float airdropMaterialsGrowth = 5f;
    [Tooltip("净水：每转化 1 单位通用水消耗的材料")] public float purifyMaterialCost = 0.5f;
    [Tooltip("净水：每 1 单位通用水转化出的洁净水")] public float purifyYield = 0.8f;
    [Tooltip("出售单价（每单位洁净水）")] public float waterSellPrice = 2f;

    [Header("僵尸")]
    [Tooltip("第 1 天夜晚僵尸数量")] public float zombieBaseCount = 6f;
    [Tooltip("每过一天僵尸数量增加多少")] public float zombieGrowthPerDay = 5f;
    [Tooltip("僵尸基础移动速度")] public float zombieSpeed = 3f;
    [Tooltip("每过一天僵尸速度增加多少")] public float zombieSpeedGrowthPerDay = 0.2f;
    [Tooltip("僵尸生命值")] public float zombieHealth = 1f;
    [Tooltip("每只僵尸每秒侵蚀地区进度的点数")] public float zombieErosionPerSecond = 2f;
    [Tooltip("僵尸距地区中心多近时停下并开始侵蚀")] public float zombieStopDistance = 3.8f;
    [Tooltip("僵尸只在夜晚前多少比例的时间内生成（0.7 = 前 70%）")] public float spawnWindowFraction = 0.7f;

    [Header("防线（炮台与水弹）")]
    [Tooltip("每发水弹消耗的武器化水")] public float waterPerShot = 1f;
    [Tooltip("炮台基础射击间隔（秒）")] public float turretFireInterval = 0.8f;
    [Tooltip("炮台基础射程")] public float turretRange = 60f;
    [Tooltip("水弹飞行速度")] public float bulletSpeed = 30f;
    [Tooltip("水弹伤害")] public float bulletDamage = 1f;
    [Tooltip("水弹命中半径")] public float bulletHitRadius = 1f;

    [Header("升级（资金购买）")]
    [Tooltip("管线效率：效果 = 每级材料消耗降低比例")]
    public UpgradeConfig pipeUpgrade = new UpgradeConfig { displayName = "管线效率", costs = new[] { 40, 80, 120 }, effectPerLevel = 0.15f };
    [Tooltip("净水效率：效果 = 每级额外增加的转化率")]
    public UpgradeConfig purifyUpgrade = new UpgradeConfig { displayName = "净水效率", costs = new[] { 50, 100, 150 }, effectPerLevel = 0.08f };
    [Tooltip("防线强度：效果 = 每级射击间隔缩短比例")]
    public UpgradeConfig defenseUpgrade = new UpgradeConfig { displayName = "防线强度", costs = new[] { 60, 120, 180 }, effectPerLevel = 0.15f };
    [Tooltip("防线强度：每级额外增加的炮台射程")] public float defenseRangePerLevel = 5f;

    [Header("体验反馈")]
    [Tooltip("开局引导总时长（秒），均分给 3 条提示")] public float tutorialSeconds = 30f;
    [Tooltip("击杀僵尸时屏幕微震幅度")] public float screenShakeAmplitude = 0.25f;
    [Tooltip("屏幕微震持续时间（秒）")] public float screenShakeDuration = 0.15f;

    /// <summary>获取某个升级项的配置。</summary>
    public UpgradeConfig GetUpgrade(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.Pipe: return pipeUpgrade;
            case UpgradeType.Purify: return purifyUpgrade;
            default: return defenseUpgrade;
        }
    }

    /// <summary>按进度返回地区颜色（分档：0~33 红 / 34~99 黄 / 100 草绿）。</summary>
    public Color ColorForProgress(float progress)
    {
        if (progress >= greenThreshold) return progressGreen;
        if (progress >= yellowThreshold) return progressYellow;
        return progressRed;
    }
}
