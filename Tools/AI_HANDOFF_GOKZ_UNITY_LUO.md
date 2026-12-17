# LUO · GOKZ Unity 开发日志

> 最近更新：2026-12-14
> 项目：`E:\Ridah\Unity\Projects\LUO`
> 用途：给后续开发者/AI快速交接当前事实和下一步。只记录会影响工作的决定与变化，不重复堆叠运动公式和逐 tick 审计过程。

## 项目与参考基线

- Unity：`6000.6.8f1`。本次通过 Unity CLI 连接到项目编辑器。
- GOKZ 源码：本地快照 `ThirdParty/gokz-master`。
- CS:GO 引擎源码：用户指定的本地目录 `ThirdParty/cstrike15_src-master`，对应 `perilouswithadollarsign/cstrike15_src` 泄漏源码；不是 Valve 官方 SDK。
- MovementAPI：项目只有 `movementapi.inc` 接口声明，没有运行时实现源码。
- 源码核对优先使用以上本地文件；本地资料缺失或用户要求时，补充官方网络源码并记录具体链接。

## 已定的运动实现

- Player 的活动运动入口使用 GOKZ KZTimer 路径：`SurfCharacter.cs` → `SourceMovementCore`（位于 `GokzKzTimerMovement.cs`），固定 `128 Hz`；Unity `CharacterController.Move` 不驱动这条路径。
- 地面/空中移动、摩擦、重力、跳跃、蹲起、碰撞 hull、坡面，以及梯子、水和运动体积已接入当前运动实现。后续日志不再逐项重复这些已落地内容；只有出现具体问题或源码证据变化时才补记。
- KZTimer 关键语义已定：`250 HU/s` 普通地面期望速度；`PRE_VELMOD_MAX = 1.104` 对应最高 `276 HU/s` 的预加速速度修正；`PERF_SPEED_CAP = 380 HU/s` 只属于 HitPerf 起跳分支。不要添加源码没有的全局最终速度截断。
- Unity 物理查询与 Source 原生 trace 并非同一实现；本地缺少 MovementAPI runtime，因此不能仅凭接口文件证明 HitPerf 内部状态完全一致。不要把这一项扩写成运动功能清单，也不要无依据改动已定运动逻辑。

## 玩家组件与输入

`Assets/Ridah/Player.prefab` 当前包含 `LZM`、`GokzRuntime`、`GokzProfile`、`GokzPlayerFeatures` 和 `GokzHud`。

玩家功能入口集中在 `GokzPlayerFeatures.cs`，涵盖 jump stats、涂鸦、测距、本地记录、回放、聊天/提示、安静模式、传送视角修正、竞速、结束处理和运动诊断。运动核心仍在 `GokzKzTimerMovement.cs`。

输入约定：滚轮上滑跳跃；涂鸦只用 **P 键按住绘制**，不再增加其他涂鸦按键。

## 本次更新（2026-11-19）

- 涂鸦已改用 URP `DecalProjector` 投射，语义对应本地 GOKZ `TE_SetupWorldDecal` 和 CS:GO 客户端 `DecalShoot`；不再用每笔一个 quad mesh 的替代实现。
- 当前启用的 `High Universal Render Deferred` Renderer 已启用 `DecalRendererFeature`。涂鸦材质使用 GOKZ 贴图，并按颜色缓存材质；P 键、连续绘制节奏和现有颜色/尺寸选项保持不变。
- 删除了旧的 quad 专用 `GokzPaint.shader`。
- Unity 编译状态：通过（`failed=false`，`errors=[]`）；Resources 材质已加载。没有进入 Play Mode，故涂鸦外观尚未目测确认。

## 碰撞问题（2026-11-20）

- 用户反馈：普通 BoxCollider 和有体积的 MeshCollider 碰撞目前看起来正常；零厚度 Plane MeshCollider 仍会卡住。
- 已修正短距离 Trace 被跳过、斜向扫掠的皮肤距离补偿，并针对零厚度平面增加起始穿面恢复及切向/离开方向命中过滤。平面迎面穿越仍应阻挡。
- 起始穿面恢复经用户运行反馈未解决问题；之后的切向命中过滤已通过 Unity 编译（`failed=false`，`errors=[]`），尚未进行运行时复测。当前不能记为已解决。
- 2026-11-25 用户反馈：窄物体夹缝、斜坡与地面交界仍会卡住。撤回上一轮无效的穿透阈值和 hull 距离换算改动。
- 坡面 `valid_plane` Trace 法线覆写经用户反馈无效，已撤回。
- 找到实体穿面查询漏检：`ProjectSettings/DynamicsManager.asset` 中 `m_QueriesHitBackfaces: 0`，角色主运动 `Physics.BoxCastNonAlloc` 查询没有覆盖该设置；Unity 非凸 MeshCollider 背面可能因此不命中。现在仅在运动 BoxCast 同步查询期间临时启用背面命中，并在 `finally` 里恢复原值。角色仍由运动代码直接移动 Transform，Unity 刚体求解器不会替代该手动扫掠。
- Source 的 `CheckStuck` 是周期性位置检查/偏移重试；GOKZ KZTimer 的 `FixDisplacementStuck` 只处理解除蹲姿后站立 hull 卡入 displacement。它们都不是任意几何夹角的强制推出逻辑。背面查询修改尚未在 Unity 运行时验证。

## 传送门递归画面黑条（2026-11-24）

- 当前问题范围仅限两扇传送门面对面、递归 RT 显示时：`recursionDepth = 1` 时，递归尽头的另一扇门显示灰色；角色穿越时，该部分正确地从灰色切换为远端场景，但正确画面上会额外闪出几条黑色长条。斜向/侧向穿越时更明显，正面穿越较轻。
- 之前已解决的“穿越前看见墙后场景”和“穿越后视角异常”不属于本次问题，不要混入诊断。
- 根因尚未确认。此前尝试固定递归层数、按相机到门洞最近点调整根视图资格，用户反馈均无效果；这两处试验改动已撤回，不能记为修复或已验证原因。
- 代码路径：`RecursivePortalCamera.cs` 生成递归 RT 和近裁剪补片；`PortalApertureRendererFeature.cs` 在不透明物体之后写门洞 Stencil 并合成 RT。Unity 6.6 本地 URP 源码显示 Deferred 材质类型占用 stencil bits 5、6，用户 bits 为 0–3；当前门户引用值 4、8 位于用户 bits 内，不能据此认定存在 stencil 位冲突。
- 下一步需在同一闪烁帧区分原始递归 RT 与最终门洞合成结果：原始 RT 已有黑条时查递归相机/出口斜裁剪；原始 RT 干净而最终画面有黑条时查 aperture stencil、近裁剪补片和合成阶段，再单独隔离补片。当前没有运行时帧捕获，不能把补片或视锥裁剪猜测写成根因。
- 本轮没有确认修复；不要保留或重新应用无效的递归深度/近门距离猜测改动。

## 重叠传送门显示（2026-11-25）

- 主相机的重叠 aperture 分别累加两扇门的 stencil 位；部分交叠区取最后成功放置的门的 `portalColour`（白色和黑色都有效）。递归终点原有的 quarter-gray 静态纹理保持不变。
- 两个洞口四个世界角点在 0.001 Unity unit 内一致时按完全重合处理：最后放置的门覆盖先放置的门。递归视图会同时隐藏两扇同位洞口表面，避免把递归终点灰色贴图画在对面门的位置。
- Unity Editor 当前就绪、`compiling=false`、活动 Console 错误数为 0；未进入 Play Mode，重叠颜色与完全重合画面仍待运行确认。
- 开口并集的边界面分类曾把任意非洞口法线轴的外露面都当作洞口侧壁，可能在相交洞口的前/后边界补出错误碰撞面（包括看起来像地面的面）。现在要求该面坐标确实等于对应洞口的开口边界，才生成侧壁；没有加回重叠放置限制。此生成修正尚未运行验证。

## 昨日改动核对与 PlayerAiming 镜头设置（2026-11-25）

- 已逐项核对 2026-11-24 的 Git 历史：`1d0f7bea`（传送门/材质与玩家视角代码）、`42249c5e`（`SceneRenderSettings`）、`ae8000f5`（传送门递归渲染、洞口合成、角色与物体出口逻辑）、`378e0223`（物体出口恢复说明）和 `a7d62a7c`（`BlackHand.shadergraph`）。这些提交都仍在当前分支中；本次镜头恢复没有改动它们。
- 按本次对话记录恢复并暴露 `PlayerAiming` 参数：CS:GO 垂直 FOV `73.73979°`、普通近平面 `0.01`、有效传送门对的近平面 `0.01905`；Prefab 已序列化这些数值。`RecursivePortalCamera.HasActivePortalPair` 提供有效门对判断。Cinemachine 组件保留原 lens FOV `60`、near clip `0.03`，`PlayerAiming` 不再引用它。
- 恢复传送出口 grounded 修正：传送后先清除入口地面实体，再立即调用 `CategorizePosition` 检测出口支撑；同步 `Grounded`、地面变换、法线、摩擦和表面速度/跳跃参数。出口无可站立支撑时仍为空中，避免 UI 在出口有地面时闪变。
- `PlayerAiming.cs` 在 `1d0f7bea` 中已有的视角角度处理和传送眼位偏移逻辑仍保留。其 11 月 24 日未提交版本没有被原样找回；当前配置依据用户在对话中给出的要求重建。11 月 24 日已提交的其他改动仍在当前分支。
- 未启动 Unity、未编译或运行游戏；镜头和传送后 grounded 行为尚未运行验证。

## 传送门出口前推与阻挡拒绝（2026-11-25）

- 角色和 PortalableObject 在映射到出口后，若碰撞体实际穿透障碍，沿出口门法线每 1 HU 搜索，最多 100 HU；第一个无穿透的位置才是可接受落点。正常清晰落点不移动，不改原传送速度与旋转。
- 角色现在先验证出口再提交传送状态（视角旋转、出口占用、速度和落地状态）。搜索范围内没有安全位置时，取消这次穿越；回退点沿入口门法线至少离开整个玩家 hull 的投影范围与碰撞皮肤，并验证入口侧碰撞，再移除朝入口门推进的速度分量。
- 动态 Rigidbody、启用了碰撞恢复的运动/变换驱动物体使用复合碰撞体进行出口查询；查询按物体碰撞层矩阵过滤，NonAlloc 重叠缓存填满时扩容重查。`ComputePenetration` 成对检查时，若传送物体 collider 不支持查询 A 形状则交换查询顺序；双方均不支持（如两个非凸 MeshCollider）时用候选 collider bounds 保守检查，不能把查询不支持当作空位。首个安全点成功后再触发传送事件。
- 动态刚体被前推到安全落点后，在下一物理步前沿当前速度做一次非分配 AABB 扫掠；若近处有阻挡，只裁掉朝阻挡面的速度分量，避免刚体冲量把相邻物体撞进墙/地面。仅出口恢复前推时执行，普通刚体运动保持原有物理行为。
- PortalableObject 的远端碰撞扫掠若同一帧符合多个相邻门，只采用运动路径上最先穿过的门；传送本身每次移动样本也只处理最先的门，不能混用后续门的另一条远端路径，避免错误碰撞法线把刚体带进地面。
- 同一个 host 上的重叠 portal carve 保持可放置。MeshCollider 的轴对齐 carve，以及平行/共面洞口的世界坐标 carve，都先裁出全部开口的源表面，再用洞口体积并集生成一次外边界，重叠区不再生成内部侧壁；源面恰好位于 through-hole 边界时也按洞内删除，避免留下假地面。非平行洞口仍用 portal-aligned clipping 回退。尚未在 Unity 运行时复测重叠地面场景。
- 物体出口搜索失败时拒绝传送；恢复上一帧入口侧姿态后，沿入口门法线把完整物体 bounds 移回入口平面外，并检查入口侧碰撞。动态 Rigidbody 恢复原速度并移除继续进入入口门的法向分量。避免把物体留在出口穿透位置，也不在失败时任意方向推开。
- 本次失败回退修正尚未通过 Unity Play Mode 运行验证；不要记为已完成运行时验证。

## 控制台接入与输入焦点（2026-12-11）

- Runtime Console 使用 `ExternalPackages/net.peeweek.console`；GOKZ 命令通过 `GokzConsoleCommand` 接入，按 `~` 开关。命令名、别名和功能说明集中在可搜索的命令目录中，日志不重复列出逐条命令。
- 控制台打开时暂停玩家输入并清空缓存按键，关闭时按打开前状态恢复；Console 清理路径也增加了初始化失败时的空引用保护。全局 `pause` 与包内已有命令冲突，GOKZ 暂停使用带命名空间的命令。
- Unity 脚本编译通过；上述输入焦点和清理路径尚未在 Play Mode 验证。改动仅在本地工作区，未提交或推送。

## GOKZ checkpoint 菜单与存点规则（2026-12-14）

- `GokzHud` 的 TP 菜单改为英文、按文字收缩的 Source 风格半透明深色面板、屏幕最左侧垂直居中，默认开启；标题按传送次数显示 PRO/NUB 与计时，顶部独立计时已隐藏。按 GOKZ 高级菜单顺序提供 CP #N、TP #N、PC、NC、Pause/Resume、Start/Restart；按用户要求不显示/不提供 Undo，也不显示 `(STOPPED)`。`gokz menu [on|off|toggle]` 控制显示，菜单关/Console 开时数字键不执行菜单命令。
- 普通 checkpoint 独立于 `GokzSaveLocation`，保存位置、视角角度、梯子法线与状态、地面状态和地面 Transform；checkpoint TP 不保存速度，并会清零角色 TP 前的当前速度。`saveloc/loadloc` 保持位置/旋转/速度语义。
- 按官方 `gokz-core/teleports.sp`，存点只允许地面或梯子状态；运行计时中检查 AntiCheckpoint，并避免 bhop/teleport 刚触发时存点。读点没有必须落地限制。Source `Checkpoint` 结构含 origin/angles/ladder normal/onLadder/ground entity，不含 velocity。菜单依据 `gokz-hud/tp_menu.sp`；用户明确不要 Undo。
- 本地能映射的触发来自 `GokzZone`：当前 bhop teleport 触发期间禁止存点，任意 teleport zone 进入后 0.15 秒禁止存点。Source 原生 `trigger_multiple` / ladder trigger 细粒度触碰跟踪未在 Unity GokzZone 中建模，是当前语义差异。
- 本地菜单第 6 项在 Stopped 时显示 Start，执行 `restart`：回到 LUO 保存起点并立即重置/启动计时；Running/Paused/Finished 时显示 Restart 并作相同动作。官方菜单的 Start/Restart handler 只 teleport to start，通常由地图 start zone 启动计时；本地立即启动是为满足该项目菜单“开始计时”的需求所作适配。
- Pause 不只跳过角色位置移动：`SurfCharacter.UpdateMovement` 暂停时会跳过整个固定运动 tick，避免冻结期间继续累积重力到缓存速度；计时停止增长但 HUD 继续显示 `(PAUSED)` 和暂停时的时间。
- 修改涉及 `GokzHud.cs`、`GokzRuntime.cs`、`GokzPlayerFeatures.cs`、`GokzTpAngleFix.cs`、`SurfCharacter.cs`、`GokzConsoleCommand.cs`、`MoveData.cs`。当前只做源码/文本检查；未启动 Unity、未运行编译或 Play Mode，屏幕布局、按键冲突、暂停恢复及 checkpoint 落地/梯子状态尚未实测。未提交或推送。

## 项目代码导航 MCP（2026-12-11）

- `Tools/LUOProjectMCP/server.py` 是本项目只读 MCP 服务，使用 Python 标准库；功能别名在同目录 `feature_aliases.json`。工具包括 `find_feature`、`search_code`、`find_console_commands`、`trace_symbol`、`find_asset_references`、`read_source`、`get_working_tree` 和控制台命令模板生成。
- 新电脑克隆后运行 `powershell -ExecutionPolicy Bypass -File Tools/LUOProjectMCP/setup.ps1`，它会根据当前路径生成本机 Codex MCP 配置；要求 Python 3.9+，Unity CLI 为可选的 Editor 实时操作层。
- Unity Editor 的场景、组件和 Console 状态通过 Unity CLI MCP 查询；代码/资源静态索引通过 `luo_project` 查询。项目本地 `.codex/config.toml` 包含本机启动配置，由 `.gitignore` 排除，不上传。
- 新增功能或命令时，命令本身使用现有 `AutoRegisterConsoleCommand` / `ConsoleCommandCatalog` 机制；需要中文自然语言检索时，把中英文叫法和关键类型补入 `feature_aliases.json`。项目 MCP 只读，不提供暂存、提交或推送操作。

## 菜单字体对齐（2026-12-17）

- 菜单原先会在同一个 TMP 文本内混用定稿重建字形与 Noto 回退字形。编辑器逐字检查发现「减少动态效果」前两字来自 LuoReferenceText，后四字来自 LuoApprovedSans。旧文本的逐字基线相同，视觉差异来自字形来源。
- 菜单 Prefab 的 24 个文本组件及运行时绑定已统一使用 Noto Sans CJK SC Regular，首页选中项使用同族 Bold。移除了文字横向拉伸、手动字距与 TAA 标题的基线偏移。菜单生成器也改为使用同一字体家族。
- Unity 编译完成，编辑器预览中检查了「减少动态效果」「高对比度」「画质预设」「渲染比例」「时间抗锯齿」，均使用 LuoApprovedSans，逐字基线差为 0。本次未进入 Play Mode。详细记录见 [UI 与设置](../Docs/UI_AND_SETTINGS.md) 和 [菜单实施记录](../Assets/Ridah/GameFramework/Docs~/MENU_UI_HANDOFF.md)。

## 图鉴搜索光标对齐（2026-12-17）

- 搜索输入文字与占位文字由 TMP MidlineLeft 改为 Left，Prefab 和生成器保持一致。编辑器预览复现了光标比字形中心高 27 个设计单位的问题，修改后中心差约 1.2 个单位。
- Unity 未报告编译失败，未进入 Play Mode。详情见 [UI 与设置](../Docs/UI_AND_SETTINGS.md) 和 [菜单实施记录](../Assets/Ridah/GameFramework/Docs~/MENU_UI_HANDOFF.md)。
- 后续修正底图遮挡光标和文字选区的问题。搜索框增加 TextArea，选区使用半透明橙色。设置行不显示勾。选项列表居中，当前选项的勾紧贴文字右侧，点击文字以外的区域关闭列表。编辑器预览验证了布局和点击处理逻辑。

## 当前工作状态

- 交接时先用 `git status --short` 确认工作区状态；不要重置、覆盖或清理用户未授权处理的改动。
- 涂鸦投影外观仍未在 Play Mode 确认；P 键绘制约定不变。
- 运动逻辑无需在每次交接中重新展开。只有用户提出具体运动问题时，才针对对应调用阶段查本地 GOKZ/CS:GO 源码并修改。

## 协作约定

1. 不把 SimpleKZ、bhop、surf 或自创规则称为 GOKZ KZTimer。
2. 修改运动规则前先找到本地源码依据；不通过猜测、任意硬截断或无关重构“修好”现象。
3. 不改用户没有要求的功能，不清理工作区里的无关文件。
4. 使用 Unity CLI 检查/处理项目；不擅自控制桌面、重启 Unity/电脑、运行游戏或测试。用户明确要求后再做相应操作。
5. 日志只维护简洁的当前结论、实际变更、验证结果和仍需处理的具体事项；历史过程不再按每个小函数重复罗列。
6. **GitHub 上传范围遵循仓库根目录 `.gitignore` 的白名单**：保留 `.gitignore`、`.gitattributes`、`Tools/AI_HANDOFF_GOKZ_UNITY_LUO.md`、`Assets/Ridah/`（含 `Assets/Ridah.meta`）、整个 `ExternalPackages/`、`Packages/`、`ProjectSettings/` 和项目导航工具 `Tools/LUOProjectMCP/`。`Assets/` 当前只纳入 `Ridah/`，不要把白名单误读成整个 `Assets/`。`Packages/manifest.json` 通过 `file:../ExternalPackages/...` 引用本地包，因此 `ExternalPackages/` 是项目依赖和 GitHub 上传范围的一部分。按项目需要修改其中内容属于项目内修改，不是项目外改动；不得因目录名含 `External` 就回避修改、排除上传或把它当成无关文件。Unity 生成的 `Library/`、`Temp/`、`Logs/`、`Obj/`、`UserSettings/`、构建目录等按 `.gitignore` 排除。根目录 `ThirdParty/` 是本地源码参考快照，不在 GitHub 上传白名单中。
7. 除非用户在**当前任务**明确要求 `commit` 或 `push`，只保留本地改动；旧任务的提交/推送授权不跨任务沿用。
