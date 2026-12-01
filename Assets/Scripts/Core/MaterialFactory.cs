// 职责：运行时创建/缓存纯色无光照材质（URP/Unlit），含半透明版本
// 依赖：URP Unlit 着色器
// 调用者：Zombie 生成、水管段、水弹、高亮圆盘、粒子等运行时生成的物体
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class MaterialFactory
{
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static Shader unlit;

    static Shader GetShader()
    {
        if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        return unlit;
    }

    public static Material Opaque(Color c) => Get(c, false);
    public static Material Transparent(Color c) => Get(c, true);

    static Material Get(Color c, bool transparent)
    {
        string key = $"{c.r:F3},{c.g:F3},{c.b:F3},{c.a:F3},{transparent}";
        if (cache.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(GetShader());
        SetColor(m, c);
        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        cache[key] = m;
        return m;
    }

    /// <summary>给材质设置颜色（兼容 _BaseColor 与 _Color）。</summary>
    public static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }
}
