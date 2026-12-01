// 职责：游戏结束 / 通关画面，显示统计并提供重开按钮
// 依赖：UIManager、GameManager、Region
// 调用者：场景 UI 物体挂载，UIManager.Current 为 GameOver / Victory 时绘制
using UnityEngine;

public class EndScreenPanel : MonoBehaviour
{
    void OnGUI()
    {
        var ui = UIManager.Instance;
        if (ui == null || (ui.Current != PanelType.GameOver && ui.Current != PanelType.Victory)) return;
        var gm = GameManager.Instance;
        bool win = ui.Current == PanelType.Victory;

        int saved = 0;
        foreach (var r in Region.All) if (r.state != RegionState.Fallen) saved++;
        int daysSurvived = win ? gm.CurrentDay : Mathf.Max(0, gm.CurrentDay - 1);

        GUI.depth = 0;
        UIStyles.Begin(out float vw, out float vh);
        UIStyles.Fill(new Rect(0, 0, vw, vh), new Color(0, 0, 0, 0.75f));
        var rect = UIStyles.CenterRect(vw, vh, 560, 400);
        UIStyles.Fill(rect, win ? new Color(0.05f, 0.2f, 0.1f, 0.95f) : new Color(0.2f, 0.05f, 0.1f, 0.95f));
        GUILayout.BeginArea(new Rect(rect.x + 24, rect.y + 20, rect.width - 48, rect.height - 40));

        GUILayout.Label(win ? "通关！" : "游戏结束", UIStyles.Big, GUILayout.Height(60));
        GUILayout.Label(win ? "你守住了这片废土，水还在流。" : "所有地区均已沦陷。", UIStyles.Center);
        GUILayout.Space(14);
        GUILayout.Label(
            $"存活天数：{daysSurvived}\n" +
            $"拯救（未沦陷）地区数：{saved} / {Region.All.Count}\n" +
            $"累计收入：{gm.TotalIncome:0}", UIStyles.Label);

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("重新开始", UIStyles.Button, GUILayout.Height(44))) gm.Restart();
        GUILayout.EndArea();
        UIStyles.End();
    }
}
