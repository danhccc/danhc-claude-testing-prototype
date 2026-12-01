// 职责：开发用自动试玩——仅当命令行带 -autotest 时启用，模拟一整局（铺管/拆管/净水/分配/夜战/结算）并检查错误
// 依赖：所有运行时系统
// 调用者：RuntimeInitializeOnLoadMethod 自动挂载（正常游玩时不会运行）
using System;
using System.Collections;
using UnityEngine;

public class AutoPlaytest : MonoBehaviour
{
    int errorCount;
    int checks, failed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in Environment.GetCommandLineArgs())
        {
            if (a == "-autotest")
            {
                var go = new GameObject("AutoPlaytest");
                go.AddComponent<AutoPlaytest>();
                return;
            }
        }
    }

    void OnEnable() { Application.logMessageReceived += OnLog; }
    void OnDisable() { Application.logMessageReceived -= OnLog; }

    void OnLog(string msg, string stack, LogType type)
    {
        if (stack != null && stack.Contains("UnityEditor.Search")) return; // 编辑器自身的索引问题，与游戏无关
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            errorCount++;
            Debug.Log($"[AutoTest] 捕获错误日志 #{errorCount}: {msg}\n{stack}");
        }
    }

    void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failed++;
        Debug.Log($"[AutoTest] {(ok ? "PASS" : "FAIL")}: {what}");
    }

    IEnumerator Start()
    {
        yield return null; yield return null;
        Time.timeScale = 6f;
        var gm = GameManager.Instance;
        var rm = ResourceManager.Instance;
        var pipes = PipeManager.Instance;
        var player = PlayerController.Instance;
        var src = WaterSource.All[0];
        Region A = null, B = null, C = null;
        foreach (var r in Region.All) { if (r.balanceIndex == 0) A = r; if (r.balanceIndex == 1) B = r; if (r.balanceIndex == 2) C = r; }

        Check(gm.Phase == GamePhase.Day && gm.CurrentDay == 1, "开局为第 1 天白天");
        Check(Region.All.Count == 3 && A != null && B != null && C != null, "场景中有 3 个地区");
        Check(Mathf.Approximately(A.dailyWaterDemand, gm.Balance.regionDailyDemand[0]), "地区需水量取自 GameBalance");

        // ---- 铺管 A ----
        float mat0 = rm.materials;
        yield return Teleport(player, src.transform.position + new Vector3(2, 0, 0));
        Check(pipes.BeginLaying(src), "从水源开始铺管");
        yield return WalkTo(player, A.transform.position + new Vector3(4, 0, 0));
        Check(pipes.SegmentCount > 5, $"走动过程中自动生成管线段（{pipes.SegmentCount} 段）");
        Check(rm.materials < mat0, $"铺管消耗材料（{mat0:0.#} → {rm.materials:0.#}）");

        // 拆除最近一段并返还
        int segBefore = pipes.SegmentCount; float matMid = rm.materials;
        pipes.RemoveLast();
        Check(pipes.SegmentCount == segBefore - 1 && rm.materials > matMid, "R 拆除末段并返还材料");
        pipes.TryFinish(A);
        Check(A.state == RegionState.Connected, "靠近地区接通后状态为已连通");

        // 拆管连锁：拆掉已完成管线的末段 → 地区断开
        pipes.RemoveLast();
        Check(A.state == RegionState.Disconnected, "拆管导致地区变回未连通");
        pipes.TryFinish(A);
        Check(A.state == RegionState.Connected, "重新接通");

        // ---- 净水与分配 ----
        float gen0 = rm.generalWater, mat1 = rm.materials;
        Debug.Log("[AutoTest] " + rm.Purify(30f));
        Check(rm.generalWater < gen0 && rm.cleanWater > 0f && rm.materials < mat1, "净水：通用水+材料→洁净水");
        Debug.Log("[AutoTest] " + rm.Allocate(A, 10, 3, 4));
        Check(A.progress > 30f && rm.pendingSaleWater >= 3f && rm.weaponWater >= 4f, $"三种分配生效（A 进度 {A.progress:0.#}%）");
        Check(A.state == RegionState.Connected, "进度未满为已连通/黄色");
        Debug.Log("[AutoTest] " + rm.Purify(60f));
        rm.Allocate(A, Mathf.CeilToInt(A.RemainingNeed), 0, 0);
        Check(A.state == RegionState.Saved && A.progress >= 99.9f, "供满后拯救完成");
        yield return null;
        Check(GameObject.Find("Highlight_" + A.regionName) != null, "拯救完成出现高亮圆盘");

        // ---- 进行多天循环 ----
        yield return RunDays(gm, rm, pipes, player, A, B, C, src);

        Debug.Log($"[AutoTest] 汇总：{checks - failed}/{checks} 通过，错误日志 {errorCount} 条，最终阶段 {gm.Phase}，第 {gm.CurrentDay} 天");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(failed == 0 && errorCount == 0 ? 0 : 2);
#endif
    }

    IEnumerator RunDays(GameManager gm, ResourceManager rm, PipeManager pipes, PlayerController player, Region A, Region B, Region C, WaterSource src)
    {
        int safety = 0;
        while (gm.Phase != GamePhase.Victory && gm.Phase != GamePhase.GameOver && safety++ < 20)
        {
            if (gm.Phase == GamePhase.Day)
            {
                // 尽量连通 B（只在第一天做一次）
                if (!B.pipeConnected && gm.CurrentDay == 1 && rm.materials > 60f)
                {
                    yield return Teleport(player, src.transform.position + new Vector3(2, 0, 0));
                    pipes.BeginLaying(src);
                    yield return WalkTo(player, B.transform.position + new Vector3(-4, 0, 0));
                    pipes.TryFinish(B);
                    Check(B.pipeConnected, "同时连通第二个地区 B");
                }
                // 净水所有可负担的通用水
                float canGeneral = Mathf.Min(rm.generalWater, rm.materials / Mathf.Max(0.01f, gm.Balance.purifyMaterialCost));
                if (canGeneral >= 1f) rm.Purify(Mathf.Floor(canGeneral));
                // 分配：A 补满，B 一部分，剩余武器化
                int clean = Mathf.FloorToInt(rm.cleanWater);
                if (A.IsConnected) { int d = Mathf.Min(Mathf.CeilToInt(A.RemainingNeed), clean); rm.Allocate(A, d, 0, 0); clean -= d; }
                clean = Mathf.FloorToInt(rm.cleanWater);
                if (B.IsConnected && clean > 0) { int d = Mathf.Min(Mathf.CeilToInt(B.RemainingNeed), clean / 2); if (d > 0) rm.Allocate(B, d, 0, 0); }
                clean = Mathf.FloorToInt(rm.cleanWater);
                if (clean > 0 && A.IsConnected) rm.Allocate(A, 0, 0, clean);
                Debug.Log($"[AutoTest] 第 {gm.CurrentDay} 天夜前：A {A.progress:0}% B {B.progress:0}% C {C.progress:0}% 武器水 {rm.weaponWater:0} 材料 {rm.materials:0} 资金 {rm.money:0}");
                gm.StartNight();
            }
            else if (gm.Phase == GamePhase.Night)
            {
                // 夜晚：玩家站在基地旁等待
            }
            else if (gm.Phase == GamePhase.Settlement)
            {
                var rep = gm.LastReport;
                Debug.Log($"[AutoTest] 第 {rep.day} 天结算：击杀 {rep.zombiesKilled}，收入 {rep.TotalIncome:0}，存活 {string.Join("/", rep.survivedRegions)}，沦陷 {string.Join("/", rep.fallenRegions)}，警告 {rep.warnings.Count}");
                Check(true, $"第 {rep.day} 天结算完成");
                gm.ContinueAfterSettlement();
            }
            yield return new WaitForSeconds(0.2f);
            // 等待阶段变化
            float t = 0f;
            var phase = gm.Phase;
            float logT = 0f;
            while (gm.Phase == phase && phase == GamePhase.Night && t < 120f)
            {
                t += Time.unscaledDeltaTime; logT += Time.unscaledDeltaTime;
                if (logT >= 2f)
                {
                    logT = 0f;
                    Debug.Log($"[AutoTest]   夜晚 剩余 {gm.PhaseTimeLeft:0}s | 僵尸 {Zombie.All.Count} 击杀 {rm.zombiesKilledToday} | 武器水 {rm.weaponWater:0} | A {A.progress:0}% B {B.progress:0}% C {C.progress:0}%");
                }
                yield return null;
            }
        }
        Check(gm.Phase == GamePhase.Victory || gm.Phase == GamePhase.GameOver, "整局流程走到通关或游戏结束");
        Debug.Log($"[AutoTest] 结局：{gm.Phase}，累计收入 {gm.TotalIncome:0}");
    }

    static IEnumerator Teleport(PlayerController p, Vector3 pos)
    {
        var cc = p.GetComponent<CharacterController>();
        cc.enabled = false; p.transform.position = new Vector3(pos.x, 1f, pos.z); cc.enabled = true;
        yield return null;
    }

    static IEnumerator WalkTo(PlayerController p, Vector3 target)
    {
        var cc = p.GetComponent<CharacterController>();
        target.y = 1f;
        int guard = 0;
        while (Vector3.Distance(p.transform.position, target) > 0.3f && guard++ < 5000)
        {
            Vector3 next = Vector3.MoveTowards(p.transform.position, target, 8f * Time.deltaTime);
            cc.enabled = false; p.transform.position = next; cc.enabled = true;
            yield return null;
        }
    }
}
