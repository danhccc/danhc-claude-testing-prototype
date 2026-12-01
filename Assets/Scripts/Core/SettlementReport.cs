// 职责：保存一天结算的数据（纯数据类）
// 依赖：无
// 调用者：SettlementCalculator 生成；SettlementPanel / EndScreenPanel 显示
using System.Collections.Generic;

public class SettlementReport
{
    public int day;
    public float waterSupplied;
    public float waterSold;
    public float saleIncome;
    public float bonusIncome;
    public int zombiesKilled;
    public bool allFallen;
    public List<string> survivedRegions = new List<string>();
    public List<string> fallenRegions = new List<string>();
    public List<string> warnings = new List<string>();

    public float TotalIncome => saleIncome + bonusIncome;
}
