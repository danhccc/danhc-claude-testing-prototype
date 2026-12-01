// 职责：为场景物体提供屏幕空间文字标签（用 OnGUI 绘制，免字体资源）
// 依赖：无
// 调用者：Region / WaterSource / BaseStation 设置文字；WorldLabelRenderer 统一绘制
using System;
using System.Collections.Generic;
using UnityEngine;

public class WorldLabel : MonoBehaviour
{
    public static readonly List<WorldLabel> All = new List<WorldLabel>();

    [Tooltip("固定文字（动态文字函数为空时使用）")] public string staticText = "";
    [Tooltip("标签相对物体中心的偏移")] public Vector3 offset = new Vector3(0, 3.2f, 0);
    [Tooltip("文字颜色")] public Color color = Color.white;
    /// <summary>动态文字（由其他脚本设置）。</summary>
    public Func<string> dynamicText;

    public string Text => dynamicText != null ? dynamicText() : staticText;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
