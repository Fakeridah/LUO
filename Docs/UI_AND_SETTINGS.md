# UI、HUD 与设置

UI 分布在玩家 Prefab、`RidahUI`、武器 Canvas、外部 Game Options 包和 Gameplay Ingredients 中。这里记录当前代码入口；哪些 Canvas/面板在实际场景启用，还要看当前场景实例。

## 玩家 HUD 与状态来源

| 界面 | 代码与资源 | 数据/配置 |
| --- | --- | --- |
| GOKZ 中央信息、速度、跳跃统计 | `RidahPlayer/Movement/GokzHud.cs`；组件序列化在 `RidahPlayer/Prefabs/Player.prefab` 的武器 UI `Canvas.prefab` 实例上 | `LZM` 速度、起跳速度和 Perf 标记；`GokzRuntime` 计时；`GokzPlayerFeatures` 的 `JumpCompleted` / `CommandCompleted`；`GokzProfile` 的显隐选项 |
| GOKZ 传送菜单 | `GokzHud.EnsureCheckpointMenu` 运行时创建紧贴文字尺寸的半透明深色面板，锚定屏幕最左侧垂直中部；默认开启，英文菜单显示 PRO/NUB 类型与计时，暂停时保持计时值。项目缩写为 `CP #N`、`TP #N`、`PC`、`NC`，不显示 `(STOPPED)`；没有屏幕顶部独立计时器 | `gokz menu [on|off|toggle]` 控制显示；菜单开且控制台关时数字键 `1` CP、`2` TP、`3` PC、`4` NC、`5` Pause/Resume、`6` Start/Restart；没有 Undo 项 |
| 旧速度 Text | `LZM.UpdateSpeedText`，`Assets/Ridah/RidahPlayer/HUD/SpeedTextManager.prefab` 及玩家 Canvas 中 `SpeedText` | 读取 `GraphicOption.displaySpeed`，显示 XZ 水平速度 |
| 传送门准星与武器 UI | `RidahWeapons/Portal/Scripts/Crosshair.cs`、`RidahWeapons/UI/Canvas.prefab`、`RidahWeapons/Portal/Prefabs/Prefabs/CrossHair.prefab` | 门放置状态/武器 UI；需按当前 Prefab 引用确认实际实例 |

`GokzHud` 的 `speedText` 序列化引用目前为空，`EnsureUi` 会从子对象 `SpeedText` 查找，并生成缺失的信息与统计 Text；已有的独立 `timerText` 会被隐藏，不会再自动创建顶部计时。`LZM.UpdateSpeedText` 也会写旧速度 Text；排查速度数字、显隐或颜色互相覆盖时，应同时检查两个写入路径和实际引用，不只修改 `GokzHud`。`GokzHud` 使用 `GokzProfile` 时，中央面板开着与底部独立速度 Text 的显示条件不同，详见 `UpdateHudText`。

该传送菜单沿用 GOKZ 高级菜单的功能顺序并按用户要求移除 Undo。SourceMod 的 Start/Restart 只请求传送到起点；本地第 6 项调用 `restart`，会传送到 LUO 当前记录的起点并立即重置/启动本地计时器。SourceMod 菜单本身不含独立计时开始命令，因此这是为本地计时流程作的适配。独立屏幕顶部计时已隐藏，面板标题按本地传送次数显示 `PRO` 或 `NUB`。UI 样式、字段和行为差异见 [GAMEPLAY_AND_EVENTS.md](GAMEPLAY_AND_EVENTS.md)。

## 两套设置存储

- `RidahPlayer/Movement/GokzProfile.cs` 保存 GOKZ 专用设置：中央面板、计时、速度、按键、deadstrafe、strafe 详情、jumpstats，以及涂鸦、提示、声音等。`StorageKey` 包含当前 `SceneManager.GetActiveScene().path`，写入 `PlayerPrefs`；对应控制台命令见 [CONSOLE.md](CONSOLE.md)。
- `ExternalPackages/net.peeweek.game-options/RuntimeSBWY/Core/GraphicOption.cs` 保存项目旧图像/操作选项，如 `displaySpeed`、`speedFontSize`、`middleWheelJump`、`autoBhop`、分辨率、刷新率、音量等；`Assets/Ridah/RidahUI/GameSettings/` 的 Toggle、Slider、Dropdown 与它或其它 `GameOption` 类绑定。**`GraphicOption.displaySpeed` 和 `GokzProfile.SpeedText` 不是同一个状态**；控制台 `sm_speed` 改后者。

`RidahUI/GameSettings/` 中的具体绑定如下；目录中脚本名和实际存储字段有不一致处，所以改设置时要查回调：

| UI 脚本 | 写入的字段/下游 |
| --- | --- |
| `DropDisplaySpeed`、`SpeedFontSize` | `GraphicOption.displaySpeed`、`speedFontSize`；前者被 `LZM.UpdateSpeedText` 读取 |
| `MiddleWheelJump`、`AutoBhop` | `GraphicOption.middleWheelJump`、`autoBhop`；当前运动路径未读取这两个字段 |
| `SensitivityVariant` | `GraphicOption.sensitivity`；`PlayerAiming` 读取 |
| `DropDownFPSKeyboardScheme` | `SpaceshipOptions.fpsKeyboardScheme`；旧 `SpaceshipFPSPlayerInput` 读取，当前 `LZM` 从 `PlayerInput.actions` 直接取方向 |
| `DropDownUpscalingMethod`、`URPAntiAliasingDropdown` | `SpaceshipOptions.upsamplingMethod`、`URPCameraOption.antiAliasing` |
| `AnisotropicSetting`、`CustomDownRefreshRate` | `GraphicOption.anisotropicFiltering`、`refreshRate`；前者还控制目标帧率下拉框可交互状态 |
| `GameVolumeSlider`、`BGMVolumeSlider`、`ShootVolumeSlider` | `GraphicOption` 音量及 `AudioOption.Apply`；BGM/射击 Slider 当前读写字段不一致，见 [RENDERING_AND_AUDIO.md](RENDERING_AND_AUDIO.md) |

当前 `RidahPlayerInput` 的 `FirstRoom` 图使用 `Q` 绑定 `GravityShift`，由 `LZM` 读取；控制台打开时忽略该按键。它与场景 `PlayerAction.GravityShift` 共用重力切换逻辑。静态搜索当前只找到 `GraphicOption.middleWheelJump` 与 `autoBhop` 被各自 Toggle 读写；`LZM.IsWheelUp` 没有读取前者，`SourceMovementCore` 使用的是 `GokzModeSettings.autoBhop`。因此这两个旧设置与当前运动入口的连接不能按 UI 名称推断。若要让设置真正控制运动，需要先确定这是否符合 KZTimer 目标，再修改运行逻辑并验证。

## 输入重绑定与其它界面

- `RidahPlayer/RidahPlayerInput.inputactions` 定义玩家动作；`RidahUI/Input/Rebinding/RebindActionUI.cs` 是可交互重绑 UI，`RebindSaveLoad.cs` 把 override JSON 存于 PlayerPrefs 键 `rebinds`，`ResetAllBindings.cs` 清除覆盖。检查控制冲突时连同输入动作、运行时直接读键路径和控制台输入一起看。
- `RidahUI/RadialMenu/ThirdParty/LegoGame-master/.../RingMenu.cs` 用鼠标角度选择扇区，`RingElement` 可触发 `Callable` 或进入子环；这是内置在 `RidahUI` 下的第三方代码，是否在当前场景使用需核对引用。
- `RidahUI/Interactive/ARUIInteractive.cs` 与 `ARUIInteractiveUser.cs` 基于 Gameplay Ingredients 的 `Interactive`/`InteractiveUser`、SphereCollider 和射线进行悬停与交互。`RidahGameplay/Dialogue/ThirdParty/HeneGames/.../DialogueUI.cs`、`SpeakSelfUI.cs` 承担对话界面；`PlayerAction` 会触发它们。
- `RidahAudio/Scripts/Cues/SubtitleManager.cs` 显示 TMP 字幕，接收暂停/恢复消息；详细音频路径见 [RENDERING_AND_AUDIO.md](RENDERING_AND_AUDIO.md)。

改 UI 时先确认目标是场景中序列化的组件、嵌套 Prefab，还是 `Awake`/`EnsureUi` 动态生成的对象；动态对象不能只靠编辑 Prefab 修复。修改绑定要检查 PlayerPrefs 中已有 override 对测试结果的影响。

## LUO 游戏框架 UI 与设置接线

`LuoGameUI` 的 `Notification` 显示设置保存等短暂提示。通知的 Image 和 CanvasGroup 禁用射线拦截，避免透明或显示中的提示遮挡菜单按钮。

`Assets/Ridah/GameFramework/LuoGameServices.cs` 创建常驻 UI/EventSystem。`LuoGameUI` 保留页面栈、数据查询、设置事务、暂停、结算、加载与错误恢复；主页、分类/章节/关卡、全局设置，以及图鉴和记录由独立、可在 Inspector 编辑的 Prefab 绘制。菜单 Prefab 使用旧 MainMenu 的 3D 背景、标题和按钮布局，选关使用旧式横向卡片浏览，设置沿用旧 Options 的 Graphic/Control/Audio 分页、下拉框和控件层级。新功能通过 `LuoMenuPrefabView`、`LuoLegacySettingsPanel` 和 `LuoLegacyUtilityPanel` 绑定目录/设置服务；固定 Prefab 与每次 `Render()` 重建的动态区域分开。其余页面继续走框架运行时控件作为回退。取消/返回音和普通点击音由常驻 AudioSource 合成。

框架 UI 的 TMP 文本使用项目默认拉丁字体，并将 `Resources/LuoCjkFont`（由 `SIMKAI.TTF` 创建的动态 TMP 字体资产）设为中文回退；`UnityEngine.UI.Text` 加载文字使用 Unity 的 `LegacyRuntime.ttf`。不要用已失效的内置字体名 `Arial.ttf`，否则 `Awake` 会在完成画布与其他 UI 对象创建前抛异常。若 TMP 字体缺少 CJK 字形，中文会显示为空白或方框。修复后已通过 Unity CLI 编译、字体资源审计，并在 `MainMenu` Play Mode 截图确认中文可见；其他页面和分辨率仍待检查。

- 游戏入口和暂停界面共用同一份全局设置。设置页先编辑副本，按“应用”后写入 `PlayerPrefs` 中的 `LUO.GameFramework.Settings.v3`，依次兼容读取 v2、v1 与旧字段；取消丢弃草稿，默认值仍需应用才保存。进度另存在 `Application.persistentDataPath/LUO/Progress.json`，不混入目录资源。
- 显示/图形设置应用到 Unity `QualitySettings`、`Screen.SetResolution`，主/音乐/效果音接入 `AudioListener.volume`、旧 `GraphicOption` 偏好和 `GameOption.Get<AudioOption>().Apply()`。每关的抗锯齿覆盖在目标场景活动后应用，离开关卡时恢复最新全局偏好。
- 速度和计时开关调用目标场景中的 `GokzProfile.SetSpeedText/SetTimerText`；移动统计映射到 `SetJumpstatsEnabled/SetShowStrafeStats`。场景 `GokzProfile.StorageKey` 读取 `SceneManager.GetActiveScene().path`，所以新框架在完整路径加载成为 Active Scene 后才应用关卡配置。SpeedText 与 GokzHud 的项目既有双写路径仍以旧 UI 文档中的说明为准；本框架不重写玩家 HUD。
- 玩家输入重绑定使用 `Resources/LuoPlayerActions.inputactions` 副本的 `InputSystem` override JSON，并写入框架设置；同时兼容项目 `RebindSaveLoad` 使用的 PlayerPrefs 键 `rebinds`。进入关卡时把同一 JSON 应用到现有 `PlayerInput`。暂停和结算时停用该输入，恢复时再启用；文字输入期间不处理 Escape 返回。
- `LuoGameServices` 监听 `ConsoleUtility.Console.onConsoleToggle`，并逐帧检查 HeneGames `DialogueUI`/`SpeakSelfUI` 当前管理器。游戏游玩中这些外部输入上下文会停用 `PlayerInput`、GOKZ 玩家快捷功能和重置热键，并隐藏检查点数字菜单；关闭后按进入前记录恢复。切场景前也会先屏蔽原关卡输入。框架 Canvas 在外部上下文激活时不接收点击或 Escape，重绑定会取消，避免同一按键同时操作游戏和界面。
- 当 Gameplay Ingredients `SubtitleManager` 没有配置文本目标时，框架给它补齐常驻 Canvas 文本目标，并增加“显示字幕”开关；字幕仍由现有 `AudioManager.PlayCueAsset`/`SubtitleManager.PlaySubtitles` 驱动。暂停/恢复经 `Messager` 发出 `PAUSE`/`UNPAUSE`，和 GOKZ 暂停计时、音频管理一起衔接。
- 准星、传送门菜单和 GOKZ 中央信息继续使用现有 Player Prefab、武器 Canvas 与 `GokzHud`。框架 HUD 只新增章节编号、操作提示、可选移动向量数据和技术信息，不另造速度或计时显示源。

2026-12-16 通过 Unity CLI 检查时 `compilationFailed=false`、`compiling=false`。Play Mode 已停止；Editor Console ground truth 最后一次采样为 0 错误、235 条警告。菜单运行验证覆盖中文文字和旧 Options 下拉控件、分类/章节/卡片导航、主页与暂停设置入口、取消设置草稿、进入 A/B/C、暂停/恢复、结算和返回；本次另实测设置页切换中英后，全屏、质量、抗锯齿和帧率下拉选项即时本地化，项目质量档名称也有对应中文。通过 EventSystem 指针事件展开旧式全屏下拉并选择“最大化窗口”后，设置草稿从窗口模式变为最大化窗口；点击取消后草稿恢复原值，PlayerPrefs 未改变。测试没有应用任何设置草稿，`Progress.json` 未改变；本地背景光照贴图可恢复旧彩色玻璃。StandaloneWindows64 Player 构建成功，BuildReport 0 错误、886 条警告。下拉展开截图和剩余验收项见菜单整合清单。超宽屏、所有旧选项的逐项实际消费者、完整输入/语言矩阵、构建版本字体实机和干净检出尚未验证。

2026-12-16 设置页从原始 MainMenu 场景恢复 Options 的控件样式和布局。旧行保持 50 px 间距，框架选项接在旧行之后。刷新率、多重采样和其他新增下拉沿用全屏模式下拉的外观；长列表支持滚轮滚动，不显示常驻滚动条。页脚保留恢复默认，移除删除本地进度。中文文本按需使用中文字体，其余文本保留原字体。刷新率下拉按 `Resolution.refreshRateRatio` 区分并保存分子/分母，应用时使用 `Screen.SetResolution(..., RefreshRate)`；旧整数 `legacyRefreshRate` 保留为 PlayerPrefs 兼容值。

2026-12-16 的定稿界面由 `Resources/Menu/LuoMenuShell.prefab` 嵌套 `UI/Menu/Prefabs/LuoApprovedMenuView.prefab`。主页和内页使用独立的可编辑控件，页面数据与操作由 `LuoGameUI.Approved.cs` 绑定。内页标签的橙色短线按可见字形居中，普通页签两端各延伸 12 个设计单位，设置页按定稿延伸 46 个单位并限制在分隔线范围内。保存等通知使用黑底、橙色细线与白字，显示在左栏下方，隐藏时停用且不拦截射线。运行截图与未验证项目见 [菜单实施记录](../Assets/Ridah/GameFramework/Docs~/MENU_UI_HANDOFF.md)。

2026-12-16 页面会话记忆保存焦点和滚动位置，返回图鉴或记录后恢复。单个可用值的下拉仍可展开。新增阴影、环境光遮蔽、泛光的可继承覆盖字段保存在现有 v3 设置中，旧设置默认继续使用工程预设。


2026-12-17 图形页在可核实独立阴影、环境光遮蔽或泛光覆盖偏离当前质量档时显示“自定义”。选择预设会清除这三项独立覆盖，存储的质量档始终使用工程索引。切换到尚未应用的其他档位时不会假定其渲染配置。

2026-12-17 的定稿字形复核使用可编辑 TMP 字体和中文回退。所有页签按可见字形居中，左右各延伸 12 个设计单位。保存提示位于左栏下方，使用黑底、橙色细线与白字，隐藏时不拦截射线。图形对比可用 Tab 进入，方向键调整，Esc 返回设置行。实际截图、测量方法和剩余差异见 [菜单实施记录](../Assets/Ridah/GameFramework/Docs~/MENU_UI_HANDOFF.md)。

2026-12-17 菜单文字统一使用 Noto Sans CJK SC Regular，首页选中项使用同族 Bold。此前重建字形与回退字体可能出现在同一个 TMP 文本中，导致字形视觉不一致。Prefab 和运行时绑定均已统一，文字使用正常字距和基线。图形页标题中的 TAA 只改变颜色。编辑器预览检查了五组文字，逐字基线差为 0。详见 [菜单实施记录](../Assets/Ridah/GameFramework/Docs~/MENU_UI_HANDOFF.md#2026-12-17-统一菜单字体)。

2026-12-17 图鉴搜索框的输入文字与占位文字改用 TMP 的 Left 对齐。原 MidlineLeft 使用 Geometry 垂直对齐，TMP 光标按局部原点居中，导致光标高于文字 27 个设计单位。Prefab 和生成器已同步修改。编辑器预览测得修复后光标中心与字形中心相差约 1.2 个设计单位。

搜索框另设带裁剪的 TextArea，避免不透明底图遮住 TMP 生成的光标和文字选区。光标使用白色，选区使用半透明橙色。设置行不显示勾。展开的选项列表居中显示，当前值的勾紧贴文字右侧。点击选项文字以外的区域关闭列表。

Windows 上若 Unity 的 `Screen.resolutions` 为某个分辨率返回无效的刷新率分数，`LuoDisplayModes` 使用 Windows 显示模式枚举补齐该分辨率的频率。当前模式保留 Unity 提供的小数精度，其余 Windows 枚举值以整数 Hz 表示。设置列表和应用前校验使用同一份模式。Unity 仅在 Windows 独占全屏播放器中支持通过 `Screen.SetResolution` 改变刷新率，编辑器只改变 Game 视图尺寸。

## 渲染关卡目录（2026-12-17）

选关页按 [渲染选章目录](RENDER_CHAPTERS.md) 的学习顺序显示分类、关卡和详情。当前为 35 个大类、847 个独立关卡，每项技术对应一个章节和一个关卡。183 项工程参考保留在文档中，不进入选关页。搜索覆盖全部分类，结果分页显示。没有关联地图的关卡显示灰色，可以查看详情，进入设置和开始游戏均禁用。原有测试关卡可通过选关页的“原有目录”切换查看，原 ID 和进度引用保留。

使用 Unity 菜单 `LUO > Game Framework > Render Catalog Maps` 按分类或编号搜索，拖入已有 `SceneAsset` 即可关联地图。清空关联会禁用关卡。关联时同步场景路径、状态并将该场景加入或启用到 Build Settings。清空关联不会删除场景或移除已有构建条目。当前目录中的 847 关尚无可确认的地图关联。

`LUO > Game Framework > Sync Render Chapters` 从文档重新同步目录。同步保留相同技术编号的关卡 ID、地图与配置。项目场景文件名以技术编号开头，或与技术名称完全一致且匹配唯一时可自动关联；通用的 `Level_1` 等名称无法确定对应技术，需要在地图窗口中明确关联。导入器不创建地图。

选关分类与横向页签共用选中下划线的字形测量。线条按可见文字居中，两端各延伸 8 个设计单位，线高统一为 3 个单位。设置选项弹层按输入模块的滚轮刻度换算，每格滚动两行，保留拖动和键盘导航。
