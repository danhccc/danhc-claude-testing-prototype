// 职责：编辑器工具——一键生成 DemoScene（地面、基地、水源、3 个地区、玩家、相机、管理器、UI）与 GameBalance 资源
// 依赖：项目内所有运行时脚本
// 调用者：菜单 Tools/末日水管工/生成 Demo 场景；或命令行 -executeMethod PlumberDemoBuilder.BuildCli
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlumberDemoBuilder
{
    const string ScenePath = "Assets/Scenes/DemoScene.unity";
    const string BalancePath = "Assets/Data/GameBalance.asset";
    const string MatDir = "Assets/Materials";

    [MenuItem("Tools/末日水管工/生成 Demo 场景")]
    public static void Build()
    {
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Data");
        EnsureFolder(MatDir);

        var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(BalancePath);
        if (balance == null)
        {
            balance = ScriptableObject.CreateInstance<GameBalance>();
            AssetDatabase.CreateAsset(balance, BalancePath);
        }

        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // 新建场景会卸载未引用资源，这里重新加载以拿到有效引用
        balance = AssetDatabase.LoadAssetAtPath<GameBalance>(BalancePath);

        // ---- 材质 ----
        var matGround = Mat("Ground", new Color(0.35f, 0.35f, 0.38f));
        var matWhite = Mat("White", Color.white);
        var matBlue = Mat("Blue", new Color(0.2f, 0.55f, 1f));
        var matRed = Mat("RegionRed", balance.progressRed);

        // ---- 光照 ----
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // ---- 地面 ----
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        float mapSize = balance.mapHalfSize * 2f + 8f; // Plane 默认 10x10
        ground.transform.localScale = new Vector3(mapSize / 10f, 1f, mapSize / 10f);
        ground.GetComponent<Renderer>().sharedMaterial = matGround;

        // ---- 基地（白色大方块 + 炮台）----
        var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseGo.name = "Base";
        baseGo.transform.position = new Vector3(0f, 1.5f, -22f);
        baseGo.transform.localScale = new Vector3(8f, 3f, 8f);
        baseGo.GetComponent<Renderer>().sharedMaterial = matWhite;
        baseGo.AddComponent<BaseStation>();
        baseGo.AddComponent<DefenseTurret>();

        // ---- 水源（蓝色球体）----
        var src = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        src.name = "WaterSource";
        src.transform.position = new Vector3(-8f, 1.5f, -2f);
        src.transform.localScale = Vector3.one * 3f;
        src.GetComponent<Renderer>().sharedMaterial = matBlue;
        src.AddComponent<WaterSource>();

        // ---- 三个地区 ----
        MakeRegion("居民区 A", RegionType.Residential, 0, new Vector3(-24f, 2f, 12f), matRed);
        MakeRegion("居民区 B", RegionType.Residential, 1, new Vector3(22f, 2f, 18f), matRed);
        MakeRegion("防御区 C", RegionType.Defense, 2, new Vector3(3f, 2f, 32f), matRed);

        // ---- 玩家（白色胶囊）----
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.position = new Vector3(0f, 1f, -12f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        player.AddComponent<CharacterController>();
        player.GetComponent<Renderer>().sharedMaterial = matWhite;
        player.AddComponent<PlayerController>();
        player.AddComponent<PlayerInteractor>();

        // ---- 相机 ----
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
        camGo.AddComponent<AudioListener>();
        var follow = camGo.AddComponent<CameraFollow>();
        follow.target = player.transform;
        camGo.transform.position = player.transform.position + new Vector3(0f, balance.cameraHeight, -balance.cameraBackDistance);

        // ---- 管理器 ----
        var mgr = new GameObject("_Managers");
        var gm = mgr.AddComponent<GameManager>();
        gm.balance = balance;
        mgr.AddComponent<ResourceManager>();
        mgr.AddComponent<UpgradeManager>();
        mgr.AddComponent<PipeManager>();
        mgr.AddComponent<ZombieSpawner>();
        mgr.AddComponent<FeedbackManager>();
        mgr.AddComponent<ScreenshotTool>();

        // ---- UI ----
        var ui = new GameObject("_UI");
        ui.AddComponent<UIManager>();
        ui.AddComponent<HudView>();
        ui.AddComponent<WorldLabelRenderer>();
        ui.AddComponent<RegionPanel>();
        ui.AddComponent<BasePanel>();
        ui.AddComponent<SettlementPanel>();
        ui.AddComponent<EndScreenPanel>();
        ui.AddComponent<TutorialOverlay>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PlumberDemoBuilder] DemoScene 已生成：" + ScenePath);
    }

    static void MakeRegion(string name, RegionType type, int index, Vector3 pos, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(4f, 4f, 4f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var r = go.AddComponent<Region>();
        r.regionName = name;
        r.regionType = type;
        r.balanceIndex = index;
        r.progress = 0f;
    }

    static Material Mat(string name, Color c)
    {
        string path = $"{MatDir}/Mat_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    /// <summary>命令行入口：Unity -batchmode -executeMethod PlumberDemoBuilder.BuildCli</summary>
    public static void BuildCli()
    {
        Build();
        BalanceDocExporter.Export();
    }
}
#endif
