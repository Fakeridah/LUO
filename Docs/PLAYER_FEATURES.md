# GOKZ 玩家功能与数据

当前 `Assets/Ridah/RidahPlayer/Prefabs/Player.prefab` 明确挂有 `GokzRuntime`、`GokzProfile`、`GokzPlayerFeatures`；`GokzHud` 挂在其嵌套的武器 UI Canvas 上。`RidahPlayer/Movement/` 还提供许多独立 `Gokz*.cs` 组件，**脚本存在不代表当前玩家 Prefab 另挂了该组件**。

## 活动集成层

| 入口 | 当前承担的职责 | 依赖/输出 |
| --- | --- | --- |
| `GokzRuntime.cs` | 模式、计时、course/checkpoint、存点、传送、run 状态 | `GokzZone`、控制台与 HUD；事件见 [GAMEPLAY_AND_EVENTS.md](GAMEPLAY_AND_EVENTS.md) |
| `GokzProfile.cs` | HUD、jumpstats、paint、quiet、提示、音量等本地选项 | `Changed` 事件；按场景路径分开的 PlayerPrefs |
| `GokzPlayerFeatures.cs` | 跳跃统计、涂鸦、测距、本地成绩、回放、消息/提示、竞速、结束处理和运动诊断 | 读 `LZM` / `GokzRuntime`；向 `GokzHud` 和其他订阅者发 `JumpStarted/JumpCompleted`、`RecordAdded`、`Message`、`RaceStarted/RacerFinished/RaceEnded`、`ViolationDetected`、`CommandCompleted` |
| `GokzHud.cs` | Canvas 信息、速度、Perf/蹲标记、计时、跳跃统计、检查点菜单 | `LZM` 状态、`GokzProfile`、`GokzPlayerFeatures` 事件；详见 [UI_AND_SETTINGS.md](UI_AND_SETTINGS.md) |

`LZM.UpdateMovement` 每 tick 调用 `GokzPlayerFeatures.RecordMovementTick`；`GokzPlayerFeatures.Update` 处理涂鸦键、竞速时间、提示和 quiet 设置，`FixedUpdate` 处理回放与运动诊断。这些功能并非都处于 `SourceMovementCore` 内，变更角色输入或禁用角色时要追两个更新路径。

`GokzHud.FormatKeys()` 在左右移动输入同时按下时将 A、D 显示为红色，松开任意一侧后恢复白色。左右输入分别来自 `MoveData`，保留同时按下的状态。

## 独立组件和对应问题入口

| 功能组 | 代码入口 | 与集成层的关系 |
| --- | --- | --- |
| 跳跃统计/光束 | `GokzJumpStats.cs`、`GokzJumpBeam.cs` | `GokzPlayerFeatures` 也做跳跃统计；若场景另挂独立组件，先核对是否重复计算/订阅 |
| 本地记录/回放/竞速 | `GokzLocalRecords.cs`、`GokzReplayRecorder.cs`、`GokzRaceSession.cs` | 集成层也有相应实现；不要只因有独立类就认为它是当前数据源 |
| 聊天、提示、安静、传送角度、结束、检测 | `GokzChat.cs`、`GokzTips.cs`、`GokzQuiet.cs`、`GokzTpAngleFix.cs`、`GokzSlayOnEnd.cs`、`GokzMovementDiagnostics.cs` | 集成层覆盖多项；看具体场景/Prefab 是否挂载与事件顺序 |
| 模型、手枪、Goto、测距 | `GokzPlayerModels.cs`、`GokzPistol.cs`、`GokzGoto.cs`、`GokzMeasureTool.cs` | 可选本地功能；先确认引用再改配置 |
| 地图语义 | `GokzZone.cs`、`GokzWaterVolume.cs`、`GokzLadder.cs`、`GokzSourceMovementVolumes.cs`、`GokzSurfaceProperties.cs` | 给运动核心提供触发、表面和环境数据；涉及碰撞/速度时连同 [MOVEMENT.md](MOVEMENT.md) 核对 |
| 移植目录 | `GokzPortManifest.cs` | 对应模块的代码内清单；`UnityAdapter` 标签和注释不等于通过逐 tick 验证 |

## 本地数据与跨电脑边界

`GokzProfile` 的键是 `GOKZ.profile.<scene path>`；`GokzPlayerFeatures` 与独立 `GokzLocalRecords` 都使用 `GOKZ.records.<scene path>`。若两套记录组件同时启用，应核对读写同一键的顺序。集成层 `SaveCurrentReplay` 默认把 `gokz-replay.json` 写入 `Application.persistentDataPath`，独立 `GokzReplayRecorder` 也可在该目录存文件。`PlayerPrefs` 和 `persistentDataPath` 是机器本地数据，不会因 Git 克隆而自动同步。

涂鸦在 `GokzPlayerFeatures` 中由 `PaintHold`/P 键或命令触发，使用 URP `DecalProjector`、`Resources/GokzPaintDecal.mat` 和贴图，控制最大痕迹数与采样间隔；相关渲染接线见 [RENDERING_AND_AUDIO.md](RENDERING_AND_AUDIO.md)。测距命令取玩家根位置并换算 HU，不能和视线射线测距混淆。

`GokzPortManifest` 与历史交接日志可用于找源模块，但判断某功能是否与 GOKZ 完全相同，仍须核对运行条件、存储语义、网络/SourceMod 专用能力和当次实测。当前本地实现使用 Unity 的 PlayerPrefs/JSON/事件，不能据此声称 Steam、SQL、全局榜单或服务器逻辑已移植。

普通 checkpoint 与 `saveloc` 是不同数据：checkpoint 保存位置、旋转、梯子及地面上下文，不保存速度；`saveloc` 继续保存并恢复速度。checkpoint 创建要求角色在地面或梯子上，读取则不需要先落地。官方源码对刚触发 bhop/teleport 条件另有时间窗；本地映射到 `GokzZone` 的 bhop teleport 触碰状态和最近 teleport 触发时间，未映射的原生 Source trigger 仍不在本地跟踪范围内。相关 UI 与规则见 [GAMEPLAY_AND_EVENTS.md](GAMEPLAY_AND_EVENTS.md)。
