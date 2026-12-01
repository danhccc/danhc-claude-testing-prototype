// 职责：夜晚结束后的结算面板——供水、出售收入、存活/沦陷地区、警告，并提供"继续"按钮
// 依赖：UIManager、GameManager（LastReport）
// 调用者：场景 UI 物体挂载，UIManager.Current == Settlement 时绘制
using UnityEngine;

public class SettlementPanel : MonoBehaviour
{
    void OnGUI()
    {
        var ui = UIManager.Instance;
        if (ui == null || ui.Current != PanelType.Settlement) return;
        var gm = GameManager.Instance;
        var rep = gm.LastReport;
        if (rep == null) return;

        GUI.depth = 0;
        UIStyles.Begin(out float vw, out float vh);
        var rect = UIStyles.CenterRect(vw, vh, 620, 560);
        UIStyles.Fill(rect, new Color(0.05f, 0.08f, 0.12f, 0.95f));
        GUILayout.BeginArea(new Rect(rect.x + 20, rect.y + 16, rect.width - 40, rect.height - 32));

        GUILayout.Label($"第 {rep.day} 天 · 结算", UIStyles.Title);
        GUILayout.Label(
            $"今日饮用供水：{rep.waterSupplied:0.#}\n" +
            $"击杀僵尸：{rep.zombiesKilled}\n" +
            $"售出囤积水：{rep.waterSold:0.#}  →  收入 {rep.saleIncome:0}\n" +
            $"居民区收益：{rep.bonusIncome:0}\n" +
            $"今日总收入：{rep.TotalIncome:0}    当前资金：{ResourceManager.Instance.money:0}", UIStyles.Label);
        GUILayout.Space(8);

        GUILayout.Label("存活地区：" + (rep.survivedRegions.Count > 0 ? string.Join("、", rep.survivedRegions) : "无"), UIStyles.Label);
        GUILayout.Label("沦陷地区：" + (rep.fallenRegions.Count > 0 ? string.Join("、", rep.fallenRegions) : "无"), UIStyles.Label);

        if (rep.warnings.Count > 0)
        {
            GUILayout.Space(8);
            var old = GUI.contentColor;
            GUI.contentColor = new Color(1f, 0.85f, 0.3f);
            GUILayout.Label("警告：\n" + string.Join("\n", rep.warnings), UIStyles.Label);
            GUI.contentColor = old;
        }

        GUILayout.FlexibleSpace();
        string btn = gm.CurrentDay >= gm.Balance.surviveDays
            ? "你撑过来了！查看通关结果"
            : $"进入第 {gm.CurrentDay + 1} 天（领取空投）";
        if (GUILayout.Button(btn, UIStyles.Button, GUILayout.Height(40))) gm.ContinueAfterSettlement();
        GUILayout.EndArea();
        UIStyles.End();
    }
}
