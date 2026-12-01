// 职责：编辑器工具——用反射读取 GameBalance 的所有字段，导出 Docs/数值清单.md（保证文档与工程字段一致）
// 依赖：GameBalance 资源（Assets/Data/GameBalance.asset）
// 调用者：菜单 Tools/末日水管工/导出数值清单；PlumberDemoBuilder.BuildCli
#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BalanceDocExporter
{
    [MenuItem("Tools/末日水管工/导出数值清单")]
    public static void Export()
    {
        var balance = AssetDatabase.LoadAssetAtPath<GameBalance>("Assets/Data/GameBalance.asset");
        if (balance == null) { Debug.LogError("找不到 Assets/Data/GameBalance.asset，请先生成 Demo 场景"); return; }

        var sb = new StringBuilder();
        sb.AppendLine("# 《末日水管工》Demo · 数值清单");
        sb.AppendLine();
        sb.AppendLine("> 由 `Tools/末日水管工/导出数值清单` 自动生成，数据来自 `Assets/Data/GameBalance.asset`，与工程字段一一对应。");
        sb.AppendLine("> 修改数值请直接在该 ScriptableObject 的 Inspector 中进行。");

        int count = 0;
        foreach (var f in typeof(GameBalance).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            var header = f.GetCustomAttribute<HeaderAttribute>();
            if (header != null)
            {
                sb.AppendLine();
                sb.AppendLine($"## {header.header}");
                sb.AppendLine();
                sb.AppendLine("| 字段 | 当前值 | 说明 |");
                sb.AppendLine("|---|---|---|");
            }
            var tip = f.GetCustomAttribute<TooltipAttribute>();
            sb.AppendLine($"| `{f.Name}` | {Format(f.GetValue(balance))} | {(tip != null ? tip.tooltip : "")} |");
            count++;
        }
        sb.AppendLine();
        sb.AppendLine($"共 {count} 个可调字段。");

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "数值清单.md");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        Debug.Log($"[BalanceDocExporter] 已导出 {count} 个字段 → {path}");
    }

    static string Format(object v)
    {
        if (v == null) return "-";
        if (v is Color c) return $"RGBA({c.r:0.##}, {c.g:0.##}, {c.b:0.##}, {c.a:0.##})";
        if (v is float fl) return fl.ToString("0.###");
        if (v is UpgradeConfig u) return $"名称 {u.displayName}；价格 [{string.Join(", ", u.costs)}]；每级效果 {u.effectPerLevel:0.###}";
        if (v is Array arr)
        {
            var parts = new string[arr.Length];
            for (int i = 0; i < arr.Length; i++) parts[i] = Format(arr.GetValue(i));
            return "[" + string.Join(", ", parts) + "]";
        }
        return v.ToString();
    }
}
#endif
