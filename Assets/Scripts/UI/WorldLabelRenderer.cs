// 职责：统一绘制所有 WorldLabel（地区名/进度、水源、基地）到屏幕上
// 依赖：WorldLabel、主相机
// 调用者：场景 UI 物体挂载
using UnityEngine;

public class WorldLabelRenderer : MonoBehaviour
{
    void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null) return;
        GUI.depth = 20;
        UIStyles.Begin(out _, out _);
        float s = UIStyles.Scale;
        foreach (var l in WorldLabel.All)
        {
            Vector3 sp = cam.WorldToScreenPoint(l.transform.position + l.offset);
            if (sp.z <= 0f) continue;
            string text = l.Text;
            var rect = new Rect(sp.x / s - 90, (Screen.height - sp.y) / s - 20, 180, 44);
            // 描边
            var shadow = new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height);
            var old = GUI.color;
            GUI.color = Color.black; GUI.Label(shadow, text, UIStyles.Center);
            GUI.color = l.color; GUI.Label(rect, text, UIStyles.Center);
            GUI.color = old;
        }
        UIStyles.End();
    }
}
