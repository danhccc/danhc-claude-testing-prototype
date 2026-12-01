// 职责：命令行自动试玩入口——打开 DemoScene 并进入 Play 模式，由 AutoPlaytest 驱动整局并输出日志
// 依赖：AutoPlaytest（运行时驱动）
// 调用者：命令行 Unity.exe -batchmode -executeMethod AutoPlaytestLauncher.Run -autotest
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AutoPlaytestLauncher
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/DemoScene.unity");
        EditorApplication.isPlaying = true;
    }
}
#endif
