// 职责：F12 截图并保存到本地（工程目录 Screenshots/，已在 .gitignore 中忽略；打包后存到 persistentDataPath）
// 依赖：无
// 调用者：场景管理物体挂载，自动运行
using System.IO;
using UnityEngine;

public class ScreenshotTool : MonoBehaviour
{
    [Tooltip("截图快捷键")] public KeyCode key = KeyCode.F12;

    void Update()
    {
        if (!Input.GetKeyDown(key)) return;
        string dir = Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"))
            : Path.Combine(Application.persistentDataPath, "Screenshots");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"shot_{System.DateTime.Now:yyyyMMdd_HHmmss}.png");
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log($"[ScreenshotTool] 截图已保存：{path}");
        HudView.Toast("截图已保存到 Screenshots 文件夹");
    }
}
