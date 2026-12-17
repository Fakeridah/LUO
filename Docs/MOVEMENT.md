# 玩家运动与 GOKZ 对照

本页描述当前 Unity 实现的位置和审计入口，不声称完整复刻 GOKZ。用户目标是 **KZTimer** 运动及其与 LUO 反向重力、失重、传送门、交互和 HUD 的正确连接。优先按源码调用顺序修正问题，不通过无来源的额外速度截断调数值。

**当前配置提醒**：`GokzRuntime.cs` 的枚举值为 `Vanilla = 0`、`SimpleKz = 1`、`KzTimer = 2`。`Assets/Ridah/RidahPlayer/Prefabs/Player.prefab` 序列化了 `mode: 1`，因此按这个 Prefab 的配置运行时选择的是 **SimpleKz**；`LZM` 在每 tick 从 `GokzRuntime.Instance.Mode` 读取模式。下面的 KZTimer 参数表描述目标模式，不能代替实际场景实例的模式检查。

## 当前调用链

`Assets/Ridah/RidahPlayer/Movement/SurfCharacter.cs` 定义玩家组件 `LZM`。`Awake` 启用 Source 碰撞并将 `Time.fixedDeltaTime` 设为运动步长；`FixedUpdate` 调用 `UpdateMovement`。该函数把缓存输入写入 `MoveData`，依据 `GokzRuntime.Mode` 选择模式，依次调用 `GokzMovementDriver.Process`、（`MoveEnabled` 时）`Move`、`Finish`，之后记录玩家功能数据并更新视角。`GokzMovementDriver.cs` 是转发层，规则位于 `GokzKzTimerMovement.cs` 的 `SourceMovementCore` 和 `GokzMovementRules.cs`。速度、perf、落地或蹲的显示还要跟到 `GokzHud.cs`、`GokzPlayerFeatures.cs`。

`SourceMovementCore` 中的 `Process` 处理上一命令状态、地面/水/梯子、蹲键、重力半步、跳跃以及地面/空中分支；`Move` 执行扫掠和步进；`Finish` 收尾状态。查具体问题时以这三个方法和它们调用的函数为准，不只看某个常量。

## 参数与采样点

| 项 | 当前代码与来源 | 含义 |
| --- | --- | --- |
| 运动步长 | `SourceMovementCore.TickRate = 128`，`EffectiveTickInterval` 由 `GokzSmoothTimeScale` 提供 | 运动命令目标 128 Hz；是否稳定达到需运行测量 |
| 单位 | `HammerUnitsPerUnityUnit = 52.4934383202f` | 核心按 HU 表示 Source 参数，在 Unity 边界换算；显示速度要确认读取的是哪一刻的速度 |
| 普通速度 | `GokzModeSettings.For(KzTimer).maxSpeed = 250` HU/s | 是普通最大期望速度基线，不是所有状态的全局速度上限 |
| 预加速 | `preVelModMax = 1.104` | `250 × 1.104 = 276` HU/s；对应 GOKZ `PRE_VELMOD_MAX`，需看 `UpdatePrestrafeModifier` 何时更新及 `GroundMove` 何时使用 |
| Perf | `perfSpeedCap = 380` HU/s | `ApplyJump` 中 KZTimer HitPerf 分支的水平速度处理，不是普通落地或空中总速度上限 |
| 地面移动 | `GroundMove` 中摩擦、加速、Source `WalkMove` 的水平 maxspeed 裁剪 | 核对前后速度、地面实体速度及显示值，避免把其它状态混作走路 |
| 蹲 | 站立 hull 72 HU、蹲 hull 54 HU；眼位 64→46 HU | `PrepareDuckInput`、`UpdateDuckState`、`FinishDuckState`、`FinishUnDuckState` 和 `LZM.UpdateGoKzViewHeight` 要一起检查 |

本机参考：`ThirdParty/gokz-master/addons/sourcemod/scripting/gokz-mode-kztimer.sp`（含 `PRE_VELMOD_MAX`、`PERF_SPEED_CAP`）；Source 移动实现位于 `ThirdParty/cstrike15_src-master/game/shared/gamemovement.cpp` 与 `game/shared/cstrike15/cs_gamemovement.cpp`。这些参考快照未进 Git，且本机只有 MovementAPI 的接口声明，没有其运行时实现；`HitPerf` 内部状态因此不能仅靠当前源码宣称完全一致。

## 碰撞、地面与重力

运动启用时 `EnableSourceCollision` 停用旧 `CharacterController`，使用 `GokzSourceHull` 的 `BoxCollider`；角色位置仍由运动代码写入 Transform，碰撞路径使用 `Physics.BoxCastNonAlloc`、`OverlapBoxNonAlloc` 等 Unity 查询。`GetCollisionMask` 从玩家 Layer 的 Unity 碰撞矩阵生成掩码；普通地面不要求特殊的 `Wall` 组件。表面参数通过 `GokzSurfaceProperties.Resolve` 取得：默认摩擦、速度系数、跳跃系数均为 `1`，`Ice`/`Ladder` 标签和自定义表面/运动体积可覆盖。零厚度 MeshCollider、坡面、窄缝及传送门洞口需要单独复测。

贴墙跳跃使用 Source `CGameMovement::TryPlayerMove` / `ClipVelocity` 的碰撞平面裁剪方式，并保留 GOKZ `gokz-momsurffix.sp` 的重试路径。Unity 的 `TryGetNearestHit` 与地面探测保留有距离命中的原始法线。只有零距离起点命中才调用 `TryGetShallowStartSolidNormal`，盒体无穿透时按两个盒体的分离轴恢复接触方向，避免用角色中心到方块最近点的斜线产生虚假的上推或顶头。该处理在每个运动 tick 的扫掠和地面分类中生效，碰撞皮肤仍为 0.001 Unity 单位。它不改变起跳速度、重力或台阶高度。

已用 Unity 中的盒体几何检查验证墙面、悬空侧面、真实顶面和旋转墙面的法线。运行时程序集与编辑器程序集已独立编译通过。新增的贴墙跳跃和撞顶编辑器测试尚待 Unity 退出 Play Mode 并重新编译后运行。

`LZM` 将失重、反向重力写入 `MoveData`；核心按重力方向切换运动 up 轴，视角高度也按方向换算。这是 LUO 的扩展，不能直接归因于原版 GOKZ。当前测试绑定为 `FirstRoom` 输入图中的 `Q`（`GravityShift`），会启用重力效果并切换方向；与场景 `PlayerAction.GravityShift` 共用同一入口。控制台打开时不处理此键。传送门会影响角色位置、眼位与落地状态；查传送后速度或跳跃时要包含 `PortablePlayer`、`PlayerAiming` 和相关 Portal 脚本。

`RidahSimpleCameraController` 用 `C` 切换 noclip，并禁用常规角色/瞄准控制。进入时按 `MoveData.reverseGravity` 将相机 roll 直接设为 0°/−180°，避免禁用玩家组件时冻结在渐变中途。输入也显式跟随重力：正常重力 E 上/Q 下，反重力 Q 上/E 下，A/D 侧向翻转，W/S 沿视线方向不变。鼠标 pitch/yaw 使用与 `PlayerAiming` 相同的重力符号。

切换重力时，`SourceMovementCore.HandleGravityDirectionChange` 保持当前碰撞盒的世界中心不动，将玩家运动原点移到新重力方向一侧；碰撞盒高度取当前实际碰撞体（站立 72 HU、蹲下 54 HU），随后立即更新盒中心、同步 Transform 并清空旧地面缓存，让下一次 `Process` 按新方向重新分类地面。该修正不重置玩家速度。代码路径已静态检查；本次没有进入 Play Mode，地面/空中切换仍需运行验证。

## 判断“源码一致”的最小证据

对一个具体行为，记录 GOKZ/CS:GO 函数与条件、Unity 对应分支、输入序列、128 tick 的每步状态、HUD 采样点、发生碰撞的 Collider/Layer/表面参数，以及运行结果。速度问题至少区分：地面移动中、落地前后、起跳前后、是否 HitPerf、是否蹲及地面是否移动。`Tests/Editor/` 里有运动规则和碰撞测试，但测试存在不等于整机运行一致；尚未在本次文档整理中运行。
