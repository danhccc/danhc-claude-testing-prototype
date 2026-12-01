# 《末日水管工》Demo（白膜原型）

Unity 6（6000.3.29f1）· URP 3D · 旧版 Input Manager · 全程纯色几何体，无美术资产、无第三方插件。
唯一验证目标：**分水的取舍好不好玩**。

## 一、怎么打开和玩

1. Unity Hub 添加项目文件夹，用 **6000.3.29f1** 打开（首次导入需要几分钟）。
2. 打开 `Assets/Scenes/DemoScene.unity`，按 Play。
3. 场景被改乱了：菜单 **Tools → 末日水管工 → 生成 Demo 场景** 可一键重建（不会覆盖 `GameBalance.asset` 里已调的数值）。
4. 想看全部数值：**Tools → 末日水管工 → 导出数值清单**，生成 `Docs/数值清单.md`。

### 操作

| 键 | 作用 |
|---|---|
| WASD | 移动 |
| E | 交互：靠近水源开始铺管 / 靠近地区接通或打开分配面板 / 靠近基地打开净水站与升级 |
| R | 拆除最近一段管线（返还 50% 材料；断开的地区立即变为未连通） |
| Esc | 关闭面板 |
| T | 调试：白天→夜晚→结算（可在 GameBalance 关闭） |
| F12 | 截图，保存到工程根目录 `Screenshots/` |

### 一局的流程

白天（90 秒）：从水源铺管接通地区 → 在基地把通用水+材料净化为洁净水 → 在已连通地区分配洁净水（饮用 / 囤积待售 / 武器化）。
夜晚（60 秒）：僵尸从地图边缘涌入，基地炮台消耗武器化水自动射击。
结算：出售囤积水、居民区收益、地区自然消耗、存活判定；存活则次日空投。存活满 5 天通关，全部沦陷则失败。

### 颜色编码

蓝：水源/水管/水弹　荧光绿：僵尸　白：玩家/基地　地区：红(0~33%) → 黄(34~99%) → 草绿(100%，并出现高亮圈)　暗紫：沦陷。

## 二、各任务验收对照

| 任务 | 怎么验 |
|---|---|
| 1 移动 | Play 后 WASD 移动，相机平滑跟随，跑到边缘被拦住；按 T 在 Console 看到状态切换日志；在 `GameBalance` 改 `playerMoveSpeed` 立即生效 |
| 2 地区 | 场景里 1 个白色基地、3 个红色地区、1 个蓝色水源球；选中地区在 Inspector 拖 `progress`，颜色按红→黄→绿变化；靠近地区按 E 看信息面板 |
| 3 铺管 | 水源旁 E 开始 → 走到地区旁 E 接通；材料随长度扣减，不足会提示并停止延伸；R 拆末段并返还 50%；拆掉已接通管线的末段，该地区变回"未连通" |
| 4 净水与分配 | 基地 E → 转化通用水；已连通地区 E → 用 -5/-1/+1/+5 设置三种去向后"确认分配"；饮用补满后进度 100%、出现高亮圈 |
| 5 夜晚 | 按 T 或等倒计时进夜晚；绿色圆锥从边缘走向地区并侵蚀；武器化水耗尽则炮台停火，地区进度归零 3 秒后沦陷变暗紫 |
| 6 日循环 | 夜晚结束弹结算面板 → 继续则次日空投；基地 E 可升级；全部沦陷显示"游戏结束"，满 5 天显示"通关"，都有重开按钮 |
| 7 收尾 | 开局 30 秒三条引导；铺管/净水/击杀有占位音；击杀有粒子与屏幕微震；F12 截图；数值清单见 `Docs/数值清单.md` |
| 8 数值 | `Docs/数值设定理由.md`；试玩记录表 `Docs/试玩记录表.md` |

## 三、代码结构

```
Assets/Scripts/
  Core/      GameBalance(数值表) GameManager(状态机) SettlementCalculator/Report MaterialFactory MeshFactory
  Player/    PlayerController PlayerInteractor CameraFollow
  World/     Region WaterSource BaseStation WorldLabel
  Pipes/     PipeManager
  Economy/   ResourceManager UpgradeManager
  Combat/    Zombie ZombieSpawner DefenseTurret WaterBullet
  UI/        UIManager UIStyles HudView RegionPanel BasePanel SettlementPanel EndScreenPanel TutorialOverlay WorldLabelRenderer
  Feedback/  FeedbackManager ScreenshotTool AutoPlaytest
  Editor/    PlumberDemoBuilder BalanceDocExporter AutoPlaytestLauncher
```

每个脚本头部三行注释写明 职责 / 依赖 / 调用者。所有可调数值在 `GameBalance`，公开字段带中文 `[Tooltip]`。

## 四、自动试玩（开发用）

命令行无界面模拟一整局（铺管、拆管、净水、分配、5 天夜战到通关），输出 `[AutoTest]` 日志，通过则退出码 0：

```powershell
& "Z:\Unity\Editor\6000.3.29f1\Editor\Unity.exe" -batchmode -nographics -projectPath "Z:\Unity\Projects\ApocalypsePlumberDemo" -executeMethod AutoPlaytestLauncher.Run -autotest -logFile Logs\play.log
```

注意：运行前需关闭已打开该项目的 Unity 编辑器。自动试玩只验证流程不出错，**不代表手感**。

## 五、有意识的偏差与默认处理（文档未写或可多种理解处）

- T 键：白天→夜晚，夜晚→结算（直接触发结算），方便调试整个循环。
- 僵尸优先攻击"已连通"地区；若没有已连通地区则攻击最近的未沦陷地区（否则不铺管就永远不会输）。
- 已连通地区每晚结束自然下降 `connectedDrainPerNight`（默认 12 点），否则一次补满后无需再供水；文档没写此项，设为 0 即可关闭。
- 拯救完成的居民区每晚给资金、防御区提升炮台射速，使"地区类型"有实际意义；均在 `GameBalance` 可调，设为 0 即关闭。
- 炮台带提前量并"预约"目标，避免多发打同一只浪费水；水弹仍是直线飞行。
- "感染警告"：文档已把污染水感染延期，本版结算里的警告改为"低进度/未连通"危险提示。
- 面板打开时玩家不能移动，但倒计时和夜晚照常进行（制造压力）。
- 打包构建未测试；Demo 目标是编辑器内验证。
