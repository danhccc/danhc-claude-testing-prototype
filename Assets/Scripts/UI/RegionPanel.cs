// 职责：地区面板——显示地区信息；已连通时可把洁净水分配为 饮用 / 囤积待售 / 武器化
// 依赖：UIManager、Region、ResourceManager
// 调用者：场景 UI 物体挂载，UIManager.Current == Region 时绘制
using UnityEngine;

public class RegionPanel : MonoBehaviour
{
    int drink, sell, weapon;
    int version = -1;
    string message = "";

    void OnGUI()
    {
        var ui = UIManager.Instance;
        if (ui == null || ui.Current != PanelType.Region || ui.SelectedRegion == null) return;
        if (version != ui.OpenVersion) { version = ui.OpenVersion; drink = sell = weapon = 0; message = ""; }

        var r = ui.SelectedRegion;
        var rm = ResourceManager.Instance;
        GUI.depth = 0;
        UIStyles.Begin(out float vw, out float vh);
        var rect = UIStyles.CenterRect(vw, vh, 560, 470);
        UIStyles.Fill(rect, new Color(0.05f, 0.08f, 0.12f, 0.93f));
        GUILayout.BeginArea(new Rect(rect.x + 18, rect.y + 14, rect.width - 36, rect.height - 28));

        GUILayout.Label(r.regionName, UIStyles.Title);
        string type = r.regionType == RegionType.Residential ? "居民区" : "防御区";
        string st = r.state == RegionState.Disconnected ? "未连通" : r.state == RegionState.Connected ? "已连通" : r.state == RegionState.Saved ? "拯救完成" : "沦陷";
        GUILayout.Label($"类型：{type}    状态：{st}\n每日需水量：{r.dailyWaterDemand:0}    拯救进度：{r.progress:0.#}%    补满还需：{r.RemainingNeed:0.#}", UIStyles.Label);
        GUILayout.Space(8);

        if (!r.IsConnected)
        {
            GUILayout.Label(r.fallen ? "该地区已沦陷，无法再供水。" : "该地区尚未连通水源。请从水源铺设水管到此处（靠近水源按 E 开始铺管）。", UIStyles.Label);
        }
        else
        {
            int floorClean = Mathf.FloorToInt(rm.cleanWater + 0.0001f);
            GUILayout.Label($"可分配洁净水：{rm.cleanWater:0.0}", UIStyles.Title);
            int maxDrink = Mathf.CeilToInt(r.RemainingNeed);
            AllocRow("饮用（提升拯救进度）", ref drink, Mathf.Min(maxDrink, floorClean - sell - weapon));
            AllocRow("囤积待售（结算时出售）", ref sell, floorClean - drink - weapon);
            AllocRow("武器化（夜晚水弹弹药）", ref weapon, floorClean - drink - sell);
            GUILayout.Space(6);
            GUILayout.Label($"预计饮用后进度：{Mathf.Min(100f, r.progress + Mathf.Min(drink, r.RemainingNeed) / r.dailyWaterDemand * 100f):0.#}%", UIStyles.Label);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("确认分配", UIStyles.Button, GUILayout.Height(34)))
            {
                message = rm.Allocate(r, drink, sell, weapon);
                drink = sell = weapon = 0;
            }
            if (GUILayout.Button("重置", UIStyles.Button, GUILayout.Height(34))) drink = sell = weapon = 0;
            GUILayout.EndHorizontal();
        }

        if (!string.IsNullOrEmpty(message)) GUILayout.Label(message, UIStyles.Label);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("关闭 (Esc)", UIStyles.Button, GUILayout.Height(32))) ui.Close();
        GUILayout.EndArea();
        UIStyles.End();
    }

    /// <summary>一行：标签 + [-5][-1] 数值 [+1][+5]；max 为该行当前允许的上限。</summary>
    static void AllocRow(string label, ref int value, int max)
    {
        max = Mathf.Max(0, max);
        value = Mathf.Clamp(value, 0, max);
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, UIStyles.Label, GUILayout.Width(250));
        if (GUILayout.Button("-5", UIStyles.Button, GUILayout.Width(44))) value -= 5;
        if (GUILayout.Button("-1", UIStyles.Button, GUILayout.Width(44))) value -= 1;
        GUILayout.Label(value.ToString(), UIStyles.Center, GUILayout.Width(50));
        if (GUILayout.Button("+1", UIStyles.Button, GUILayout.Width(44))) value += 1;
        if (GUILayout.Button("+5", UIStyles.Button, GUILayout.Width(44))) value += 5;
        GUILayout.EndHorizontal();
        value = Mathf.Clamp(value, 0, max);
    }
}
