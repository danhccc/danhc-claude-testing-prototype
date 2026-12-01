// 职责：基地面板——净水处理（通用水+材料→洁净水）与资金升级（管线/净水/防线）
// 依赖：UIManager、ResourceManager、UpgradeManager、GameBalance
// 调用者：场景 UI 物体挂载，UIManager.Current == Base 时绘制
using UnityEngine;

public class BasePanel : MonoBehaviour
{
    string message = "";
    int version = -1;

    void OnGUI()
    {
        var ui = UIManager.Instance;
        if (ui == null || ui.Current != PanelType.Base) return;
        if (version != ui.OpenVersion) { version = ui.OpenVersion; message = ""; }

        var rm = ResourceManager.Instance;
        var up = UpgradeManager.Instance;
        var b = GameManager.Instance.Balance;
        GUI.depth = 0;
        UIStyles.Begin(out float vw, out float vh);
        var rect = UIStyles.CenterRect(vw, vh, 600, 560);
        UIStyles.Fill(rect, new Color(0.05f, 0.08f, 0.12f, 0.93f));
        GUILayout.BeginArea(new Rect(rect.x + 18, rect.y + 14, rect.width - 36, rect.height - 28));

        GUILayout.Label("基地 · 净水处理站", UIStyles.Title);
        GUILayout.Label($"通用水：{rm.generalWater:0.#}    材料：{rm.materials:0.#}    洁净水：{rm.cleanWater:0.0}    资金：{rm.money:0}", UIStyles.Label);
        GUILayout.Label($"转化规则：每 1 通用水消耗 {b.purifyMaterialCost:0.##} 材料，产出 {up.PurifyYield:0.##} 洁净水", UIStyles.Small);
        GUILayout.Space(4);

        GUILayout.BeginHorizontal();
        PurifyButton(rm, 1);
        PurifyButton(rm, 5);
        PurifyButton(rm, 10);
        if (GUILayout.Button("全部转化", UIStyles.Button, GUILayout.Height(34)))
        {
            float all = rm.generalWater;
            float affordable = b.purifyMaterialCost > 0f ? Mathf.Min(all, rm.materials / b.purifyMaterialCost) : all;
            message = rm.Purify(Mathf.Floor(affordable * 10f) / 10f);
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(14);
        GUILayout.Label("升级（消耗资金）", UIStyles.Title);
        UpgradeRow(UpgradeType.Pipe, $"每级材料消耗 -{b.pipeUpgrade.effectPerLevel * 100:0}%", rm, up);
        UpgradeRow(UpgradeType.Purify, $"每级转化率 +{b.purifyUpgrade.effectPerLevel:0.##}", rm, up);
        UpgradeRow(UpgradeType.Defense, $"每级射击间隔 -{b.defenseUpgrade.effectPerLevel * 100:0}%，射程 +{b.defenseRangePerLevel:0}", rm, up);

        GUILayout.Space(8);
        if (!string.IsNullOrEmpty(message)) GUILayout.Label(message, UIStyles.Label);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("关闭 (Esc)", UIStyles.Button, GUILayout.Height(32))) ui.Close();
        GUILayout.EndArea();
        UIStyles.End();
    }

    void PurifyButton(ResourceManager rm, int amount)
    {
        string label = $"转化 {amount}\n(材料 {rm.PurifyMaterialCost(amount):0.#})";
        if (GUILayout.Button(label, UIStyles.Button, GUILayout.Height(44))) message = rm.Purify(amount);
    }

    void UpgradeRow(UpgradeType t, string effect, ResourceManager rm, UpgradeManager up)
    {
        var cfg = GameManager.Instance.Balance.GetUpgrade(t);
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{cfg.displayName}  Lv {up.GetLevel(t)}/{up.MaxLevel(t)}\n{effect}", UIStyles.Label, GUILayout.Width(380));
        if (up.IsMax(t)) GUILayout.Label("已满级", UIStyles.Center, GUILayout.Width(120));
        else if (GUILayout.Button($"升级 ({up.NextCost(t)} 资金)", UIStyles.Button, GUILayout.Width(150), GUILayout.Height(40)))
            message = up.TryBuy(t);
        GUILayout.EndHorizontal();
    }
}
