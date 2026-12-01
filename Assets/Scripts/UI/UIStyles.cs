// 职责：IMGUI 公共样式与分辨率缩放（所有 OnGUI 面板共用，按 720p 虚拟分辨率排版）
// 依赖：无
// 调用者：HudView 及所有面板
using UnityEngine;

public static class UIStyles
{
    public static GUIStyle Label, Title, Small, Button, Center, Big;
    static bool inited;

    public static float Scale => Screen.height / 720f;

    /// <summary>开始按 720p 虚拟分辨率绘制，返回虚拟屏幕宽高。</summary>
    public static void Begin(out float vw, out float vh)
    {
        float s = Scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        vw = Screen.width / s;
        vh = Screen.height / s;
        Init();
    }

    public static void End() { GUI.matrix = Matrix4x4.identity; }

    static void Init()
    {
        if (inited && Label != null) return;
        Label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
        Label.normal.textColor = Color.white;
        Title = new GUIStyle(Label) { fontSize = 24, fontStyle = FontStyle.Bold };
        Big = new GUIStyle(Label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        Small = new GUIStyle(Label) { fontSize = 13 };
        Center = new GUIStyle(Label) { alignment = TextAnchor.MiddleCenter };
        Button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
        inited = true;
    }

    /// <summary>画一个纯色矩形背景。</summary>
    public static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static Rect CenterRect(float vw, float vh, float w, float h)
    {
        return new Rect((vw - w) * 0.5f, (vh - h) * 0.5f, w, h);
    }
}
