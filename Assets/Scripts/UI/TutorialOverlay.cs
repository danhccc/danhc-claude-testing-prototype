// 职责：开局引导——在屏幕中央依次显示三条操作提示（总时长在 GameBalance.tutorialSeconds），之后消失
// 依赖：GameBalance
// 调用者：场景 UI 物体挂载
using UnityEngine;

public class TutorialOverlay : MonoBehaviour
{
    [Tooltip("三条引导文字")]
    public string[] tips =
    {
        "WASD 移动。走到蓝色水源球附近，准备铺设水管",
        "靠近水源按 E 开始铺管，走到红色地区旁再按 E 接通（R 拆除末段）",
        "回基地按 E 把水净化，再在已连通地区按 E 分配：饮用救人，武器化挡住夜晚的僵尸"
    };

    float elapsed;

    void Update()
    {
        // 面板打开不计时，保证玩家真的"看完"；只在第 1 天计时
        if (GameManager.Instance.CurrentDay == 1) elapsed += Time.deltaTime;
    }

    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        float total = gm.Balance.tutorialSeconds;
        if (gm.CurrentDay != 1 || elapsed >= total) return;
        if (UIManager.Instance != null && UIManager.Instance.BlocksInput) return;

        int idx = Mathf.Clamp(Mathf.FloorToInt(elapsed / (total / tips.Length)), 0, tips.Length - 1);
        GUI.depth = 5;
        UIStyles.Begin(out float vw, out float vh);
        var r = UIStyles.CenterRect(vw, vh, 720, 90);
        r.y = vh * 0.62f;
        UIStyles.Fill(r, new Color(0, 0, 0, 0.7f));
        GUI.Label(new Rect(r.x + 16, r.y + 8, r.width - 32, 26), $"引导 {idx + 1}/{tips.Length}", UIStyles.Small);
        GUI.Label(new Rect(r.x + 16, r.y + 28, r.width - 32, r.height - 30), tips[idx], UIStyles.Label);
        UIStyles.End();
    }
}
