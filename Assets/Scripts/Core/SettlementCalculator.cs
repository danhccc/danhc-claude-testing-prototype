// 职责：夜晚结束时执行结算计算（地区自然衰减、出售囤积水、居民区收益、生成报告）
// 依赖：Region、ResourceManager、GameManager、GameBalance
// 调用者：GameManager.EndNight
using UnityEngine;

public static class SettlementCalculator
{
    public static SettlementReport Run(int day)
    {
        var b = GameManager.Instance.Balance;
        var rm = ResourceManager.Instance;
        var report = new SettlementReport { day = day };

        // 1) 地区夜间结算：已连通者消耗进度，未连通者缓慢衰减
        foreach (var region in Region.All) region.ApplyNightEnd();

        // 2) 出售囤积待售的水
        report.waterSold = rm.pendingSaleWater;
        report.saleIncome = report.waterSold * b.waterSellPrice;
        rm.pendingSaleWater = 0f;

        // 3) 拯救完成的居民区提供额外资金
        foreach (var region in Region.All)
            if (region.state == RegionState.Saved && region.regionType == RegionType.Residential)
                report.bonusIncome += b.savedResidentialIncome;

        rm.AddMoney(report.TotalIncome);

        // 4) 统计
        report.waterSupplied = rm.drinkSuppliedToday;
        report.zombiesKilled = rm.zombiesKilledToday;
        foreach (var region in Region.All)
        {
            if (region.state == RegionState.Fallen) report.fallenRegions.Add(region.regionName);
            else
            {
                report.survivedRegions.Add(region.regionName);
                if (region.progress < b.dangerThreshold)
                    report.warnings.Add($"{region.regionName} 进度仅 {region.progress:0}%，明晚极易沦陷");
                if (!region.IsConnected)
                    report.warnings.Add($"{region.regionName} 尚未连通水源，进度正在衰减");
            }
        }
        report.allFallen = report.survivedRegions.Count == 0;
        return report;
    }
}
