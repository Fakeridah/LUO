# 游戏流程、场景动作与事件

LUO 同时使用 GOKZ 风格本地运行状态、Gameplay Ingredients 的 `Callable` 场景动作，以及 Unity 的 Prefab/Scene 序列化引用。排查“按键/进区域后什么都没发生”时，必须沿这三层追踪，不能只搜索 C# 方法名。

## 本地跑图状态

`RidahPlayer/Movement/GokzRuntime.cs` 管 `GokzMode`、`Stopped/Running/Paused/Finished`、计时、course、checkpoint、存点、传送次数和有效性。对外事件包括 `ModeChanged`、运行开始/暂停/恢复/停止/结束、`CheckpointReached`、`CheckpointMade`、`Teleported`、`SaveLocationChanged`。`GokzPlayerFeatures`、`GokzHud` 和命令系统通过这些状态或事件提供本地跳跃统计、回放、记录、消息和显示；它不是 SourceMod 网络/Steam/SQL 服务。

`RidahPlayer/Movement/GokzZone.cs` 使用触发 Collider，把 `Start`、`End`、`Stop`、`Checkpoint`、`Reset`、`Teleport`、`AntiBhop`、`AntiCheckpoint`、`AntiPause`、`AntiJumpstats` 等类型送入 `GokzRuntime.HandleZone`。传送区域另有目标 Transform、延迟、是否采用目标角度、速度重置和相对位置等序列化选项。查区域行为时还要查 `HandleZoneExit`，因为反作弊/限制状态可能在离开区域时撤销。

### GOKZ checkpoint 和传送菜单

官方 `gokz-core/teleports.sp` 的 `CanMakeCheckpoint` 要求玩家存点时在地面或梯子上；计时运行时还会受 AntiCheckpoint 区域限制，并拒绝刚触发 bhop/teleport 条件的时刻。这个限制针对**创建 checkpoint**，读取 checkpoint 没有“必须落地”条件。官方 `Checkpoint` 保存 origin、view angles、ladder normal、on-ladder 状态和 ground entity，不含速度；速度状态属于单独的 SaveLoc 功能。参考：[checkpoint 条件](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/gokz-core/teleports.sp)、[Checkpoint 结构](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/include/gokz/core.inc)、[bhop trigger 时间窗](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/gokz-core/map/triggers.sp)。

本地 `GokzCheckpoint` 现在保存位置、旋转、梯子法线/状态及地面 Transform，不从存点恢复速度。创建受地面/梯子、运行中 AntiCheckpoint、当前 bhop teleport 区和 teleport 触发后的 0.15 秒时间窗约束；读取则独立于地面状态。GokzZone 是本地可观察的触发来源，本实现不能读取 SourceMod 中未映射到 `GokzZone` 的原生 `trigger_multiple`，所以该部分与官方触发统计仍有差异。

官方高级 TP 菜单顺序是 Checkpoint、Teleport、Prev CP、Next CP、Undo TP、Pause/Resume、Start/Restart；本地菜单按用户要求去掉 Undo，显示英文六项并放在屏幕左侧中部。菜单数字只在菜单显示且 Console 关闭时处理。第 5 项 Pause/Resume 控制本地计时和玩家移动；第 6 项显示 Start 或 Restart，并调用本地 restart：传送到本地起点且立即重置/启动计时器。官方 Start/Restart 处理器只传送到起点，计时通常由地图起点区域启动，因此第 6 项是有意的 Unity 本地适配。官方菜单实现见 [tp_menu.sp](https://github.com/KZGlobalTeam/gokz/blob/master/addons/sourcemod/scripting/gokz-hud/tp_menu.sp)。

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
