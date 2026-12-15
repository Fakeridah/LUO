# 游戏流程、场景动作与事件

LUO 同时使用 GOKZ 风格本地运行状态、Gameplay Ingredients 的 `Callable` 场景动作，以及 Unity 的 Prefab/Scene 序列化引用。排查“按键/进区域后什么都没发生”时，必须沿这三层追踪，不能只搜索 C# 方法名。

## 本地跑图状态

`RidahPlayer/Movement/GokzRuntime.cs` 管 `GokzMode`、`Stopped/Running/Paused/Finished`、计时、course、checkpoint、存点、传送次数和有效性。对外事件包括 `ModeChanged`、运行开始/暂停/恢复/停止/结束、`CheckpointReached`、`CheckpointMade`、`Teleported`、`SaveLocationChanged`。`GokzPlayerFeatures`、`GokzHud` 和命令系统通过这些状态或事件提供本地跳跃统计、回放、记录、消息和显示；它不是 SourceMod 网络/Steam/SQL 服务。

`RidahPlayer/Movement/GokzZone.cs` 使用触发 Collider，把 `Start`、`End`、`Stop`、`Checkpoint`、`Reset`、`Teleport`、`AntiBhop`、`AntiCheckpoint`、`AntiPause`、`AntiJumpstats` 等类型送入 `GokzRuntime.HandleZone`。传送区域另有目标 Transform、延迟、是否采用目标角度、速度重置和相对位置等序列化选项。查区域行为时还要查 `HandleZoneExit`，因为反作弊/限制状态可能在离开区域时撤销。

### GOKZ checkpoint 和传送菜单

官方 `gokz-core/teleports.sp` 的 `CanMakeCheckpoint` 要求玩家存点时在地面或梯子上；计时运行时还会受 AntiCheckpoint 区域限制，并拒绝刚触发 bhop/teleport 条件的时刻。这个限制针对**创建 checkpoint**，读取 checkpoint 没有“必须落地”条件。官方 `Checkpoint` 保存 origin、view angles、ladder normal、on-ladder 状态和 ground entity，不含速度；速度状态属于单独的 SaveLoc 功能。参考：[checkpoint 条件](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/gokz-core/teleports.sp)、[Checkpoint 结构](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/include/gokz/core.inc)、[bhop trigger 时间窗](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/gokz-core/map/triggers.sp)。

本地 `GokzCheckpoint` 保存位置、视角角度、梯子法线/状态、地面状态及地面 Transform，不保存速度；执行 checkpoint TP 时会清零角色当前速度，避免沿用 TP 前的动量。`saveloc/loadloc` 仍单独保存并恢复速度。创建受地面/梯子、运行中 AntiCheckpoint、当前 bhop teleport 区和 teleport 触发后的 0.15 秒时间窗约束；读取则独立于地面状态。GokzZone 是本地可观察的触发来源，本实现不能读取 SourceMod 中未映射到 `GokzZone` 的原生 `trigger_multiple`，所以该部分与官方触发统计仍有差异。

官方高级 TP 菜单顺序是 Checkpoint、Teleport、Prev CP、Next CP、Undo TP、Pause/Resume、Start/Restart；本地菜单按用户要求去掉 Undo，默认开启，显示英文六项、按文字收缩的半透明深色面板并放在屏幕最左侧中部。选项缩写为 `CP #N`、`TP #N`、`PC`、`NC`；Stopped 状态不额外显示占空间的文字。单独的屏幕顶部计时已隐藏；菜单标题按传送次数显示 `PRO` 或 `NUB` 与计时。官方 GOKZ 文档将其称为计时文本的 PRO/NUB 指示器，官方回放代码在 teleports used 大于 0 时标成 NUB。菜单数字只在菜单显示且 Console 关闭时处理。第 5 项 Pause/Resume 冻结/恢复整个本地固定运动 tick，并冻结/恢复计时；暂停时计时仍显示且保持数值。第 6 项显示 Start 或 Restart，并调用本地 restart：传送到本地起点且立即重置/启动计时器。官方 Start/Restart 处理器只传送到起点，计时通常由地图起点区域启动，因此第 6 项是有意的 Unity 本地适配。参考：[tp_menu.sp](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/gokz-hud/tp_menu.sp)、[官方命令说明](https://github.com/KZGlobalTeam/gokz/blob/master/COMMANDS.md)、[回放的 PRO/NUB 判定](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/gokz-replays/playback.sp)。

上述代码改动尚未在 Unity Play Mode 验证；特别要确认 Canvas 实际锚点和字体尺寸、暂停恢复移动、坡面/梯子存读点与 teleport zone 窗口。不要将静态源码核对表述为运行验证通过。

`RidahGameplay/Time/TimeKeeper.cs` 是另一套基于 `Time.deltaTime` 与 `Callable` 的场景计时器，配有 `TimeKeeperAction.cs` 和 `TimeKeeperDisplay.cs`。它与 `GokzRuntime.RunTime` 不同；`GokzHud` 也有查找 `TimeKeeper` 的路径。分析计时显示时应确认正在显示哪一个计时器。

## 玩家和场景动作

`RidahPlayer/Gameplay/PlayerAction.cs` 是 Gameplay Ingredients `ActionBase`。当前枚举覆盖：锁跳/视角/射击、重置起点或位置/速度/缩放、反转或启停重力、冻结玩家、清除抓取物、重置关卡推力、对话与自述切换、传送位置调整。典型连接：

| 动作 | 实际写入 |
| --- | --- |
| `ResetSpawnPos` | 将 `spawnPos`（为空则动作自身 Transform）的坐标/旋转写入 `LZM._startPosition/_startRotation`；这一步本身并不立刻移动角色 |
| `ResetPos` | 置 `LZM._isReset`，有 `resetPos` 时写目标位置/角度；随后由玩家更新路径处理 |
| `LockShoot` | 遍历 `LZM.weapon` 并写 `lockShoot = !LockShoot`；数组项和目标武器自有输入也要核对 |
| `GravityShift` / `GravityEnabled` | 修改 `LZM._reverseGravity` / `_useGravityEffect`，下个运动 tick 反映到 `MoveData` |
| `Freeze` | 修改 `MoveEnabled`、`crouchingEnabled`、`jumpEnabled`；其恢复值是代码中的固定布尔值 |
| `PortalTransport` | 写玩家重置目标并按入口/出口 Transform 换算角度；与 `Portal.cs` 的直接穿越路径分开检查 |

`RidahGameplay/CustomTrick/Actions/` 包含 `PickupAction`（环形菜单物品）、`ParticleAction`、`TransformAction`、`ToggleComponentAction`、`UnlockedLevelAction`、`OnTriggerAction` 和 `RidahTrickAction`（视角/投射器匹配）。`CustomTrick/Events/` 包含按键、按钮和控制台开关等事件。`RaycastInteract.cs` 在 `LateUpdate` 根据 `trigger` 调用 `eventsTrue/eventsFalse`。`LevelLogic/level1/` 与 `LevelOther/` 是关卡特定行为，不应误当成 GOKZ 通用规则。

## 查事件的顺序

先找触发对象和场景/Prefab 中的 `Callable[]`、UnityEvent 序列化目标；再查动作类 `Execute`，最后跟到玩家/武器/门/界面实际写入位置。`luo_project.find_asset_references` 能定位 GUID 的静态资源引用，但对运行时注册、`Callable` 动态调用和生成对象须结合代码及 Editor 当前实例确认。避免只根据脚本存在就宣称场景已接线。

## LUO 框架关卡流程

`Assets/Ridah/GameFramework/` 通过 Gameplay Ingredients 的 `LevelStreamingManager` 执行内容场景 `Replace`，用 `LuoSceneTransitionAction : ActionBase` 作为 `Callable` 回调。调用同时提供场景完整路径作为列表项和 `sceneToActivate`；该 GPI 版本仅在两者完全相等时执行 `LoadSceneMode.Single`。加载完成后显式设置目标为 Active Scene，再按目录 ID 注册关卡；随后以 additive 方式恢复 Bootstrap 锚点，而不切换 Active Scene。GPI Manager 与游戏服务根对象均由各自机制常驻。

`LuoGameServices.Awake` 在首帧更新前把框架加载遮罩绑定到自动创建的 GPI Manager。该本地 Gameplay Ingredients 版本会在没有加载 UI 的场景中自动创建 `LevelStreamingManager`；其进度 UI 字段为可选，因此 `Update` 对空引用跳过绘制，避免未配置的场景持续抛 `NullReferenceException`。

测试场景资源及运行组件：

| 组件/场景 | 用途 |
| --- | --- |
| `LuoLevelRuntime` | 以稳定 ID 关联目录；开始、直接打开测试场景、重试或恢复时定位出生点并重置 `LZM.MoveData.Velocity/Origin`。缺少玩家或有效出生点时转错误页，不把半初始化关卡标记为游玩 |
| `LuoSpawnPoint` | 关卡起点；`pointId` 由目录引用 |
| `LuoCheckpointAnchor` | 玩家进入后按本关保存权限与自动保存选项写检查点 ID，并让 `GokzRuntime` 保存当前位置；重复触发相同检查点不重复写入 |
| `LuoFinishTrigger` | 玩家进入时调用单一 `CompleteCurrentLevel`；结算入口有一次性门控，并停用其它完成触发器 |
| `Test_A/B/C.unity` | 均引用既有 `Player.prefab` 和序列化 `GokzRuntime.mode = 1 (SimpleKz)`；A 额外放置检查点和每关抗锯齿覆盖 |

暂停和结算会停用 `PlayerInput`、GOKZ 功能输入和玩家重置热键，并隐藏 GOKZ 数字检查点菜单。暂停时服务发出 Gameplay Ingredients `Messager.Send("PAUSE")`，恢复或离开暂停场景时发出 `UNPAUSE`；GOKZ run、输入、鼠标锁定和 `timeScale` 同步处理。关卡完成可以来自 `LuoFinishTrigger` 或 `GokzRuntime.RunFinished`，均汇入同一结算方法。

现有 `UnlockedLevelAction` 完成旧式名称写入后调用 `LuoGameServices.ImportLegacyCompletion`，再按 `legacyCompletionNames` 映射到稳定 ID；未知旧名称保留为 `legacy:` 记录。框架代码和场景结构由 CLI/Editor 静态核验通过；主菜单往返、检查点触发/恢复、暂停与重复完成信号尚未进入 Play Mode 验证。
