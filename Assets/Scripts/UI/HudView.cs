// 职责：常驻 HUD——左上角资源、顶部中央阶段与倒计时、底部交互提示、飘字提示（Toast）
// 依赖：GameManager、ResourceManager、PlayerInteractor、PipeManager、Zombie
// 调用者：场景 UI 物体挂载；其他脚本通过静态方法 HudView.Toast 弹提示
using System.Collections.Generic;
using UnityEngine;

public class HudView : MonoBehaviour
{
    class ToastItem { public string text; public float expire; }
    static readonly List<ToastItem> toasts = new List<ToastItem>();

    [Tooltip("飘字提示显示时长（秒）")] public float toastSeconds = 3f;

    /// <summary>弹一条屏幕提示。</summary>
    public static void Toast(string msg)
    {
        toasts.Add(new ToastItem { text = msg, expire = Time.unscaledTime + 3f });
        if (toasts.Count > 4) toasts.RemoveAt(0);
    }

    void OnGUI()
    {
        var gm = GameManager.Instance;
        var rm = ResourceManager.Instance;
        if (gm == null || rm == null) return;
        GUI.depth = 10;
        UIStyles.Begin(out float vw, out float vh);

        // ---- 左上：资源 ----
        var box = new Rect(10, 10, 230, 176);
        UIStyles.Fill(box, new Color(0, 0, 0, 0.55f));
        GUI.Label(new Rect(20, 14, 220, 170),
            $"第 {gm.CurrentDay} / {gm.Balance.surviveDays} 天\n" +
            $"通用水(今日限量)  {rm.generalWater:0}\n" +
            $"材料  {rm.materials:0}\n" +
            $"资金  {rm.money:0}\n" +
            $"洁净水  {rm.cleanWater:0.0}\n" +
            $"武器化水  {rm.weaponWater:0}\n" +
            $"囤积待售  {rm.pendingSaleWater:0}", UIStyles.Label);

        // ---- 顶部中央：阶段与倒计时 ----
        string phase = GameManager.PhaseName(gm.Phase);
        string top = (gm.Phase == GamePhase.Day || gm.Phase == GamePhase.Night)
            ? $"{phase}  剩余 {Mathf.CeilToInt(Mathf.Max(0f, gm.PhaseTimeLeft))} 秒"
            : phase;
        var topRect = new Rect(vw * 0.5f - 160, 10, 320, 38);
        UIStyles.Fill(topRect, gm.Phase == GamePhase.Night ? new Color(0.1f, 0.05f, 0.25f, 0.8f) : new Color(0.1f, 0.3f, 0.5f, 0.7f));
        GUI.Label(topRect, top, UIStyles.Center);
        if (gm.Phase == GamePhase.Night)
        {
            GUI.Label(new Rect(vw * 0.5f - 160, 50, 320, 24), $"场上僵尸：{Zombie.All.Count}", UIStyles.Center);
        }

        // ---- 底部：提示与操作说明 ----
        var interactor = PlayerInteractor.Instance;
        string prompt = interactor != null ? interactor.CurrentPrompt : "";
        if (!string.IsNullOrEmpty(prompt))
        {
            var r = new Rect(vw * 0.5f - 260, vh - 100, 520, 34);
            UIStyles.Fill(r, new Color(0, 0, 0, 0.65f));
            GUI.Label(r, prompt, UIStyles.Center);
        }
        string hint = "WASD 移动 | E 交互 | R 拆除末段管线" + (gm.Balance.enableDebugKeys ? " | T 调试切换阶段" : "") + " | F12 截图";
        GUI.Label(new Rect(10, vh - 28, 700, 24), hint, UIStyles.Small);

        // ---- 飘字 ----
        toasts.RemoveAll(t => Time.unscaledTime > t.expire);
        float y = vh * 0.28f;
        foreach (var t in toasts)
        {
            var r = new Rect(vw * 0.5f - 300, y, 600, 30);
            UIStyles.Fill(r, new Color(0, 0, 0, 0.6f));
            GUI.Label(r, t.text, UIStyles.Center);
            y += 34;
        }
        UIStyles.End();
    }
}
