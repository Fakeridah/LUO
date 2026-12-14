# UI、HUD 与设置

UI 分布在玩家 Prefab、`RidahUI`、武器 Canvas、外部 Game Options 包和 Gameplay Ingredients 中。这里记录当前代码入口；哪些 Canvas/面板在实际场景启用，还要看当前场景实例。

## 玩家 HUD 与状态来源

| 界面 | 代码与资源 | 数据/配置 |
| --- | --- | --- |
| GOKZ 中央信息、速度、顶部计时、跳跃统计 | `RidahPlayer/Movement/GokzHud.cs`；组件序列化在 `RidahPlayer/Prefabs/Player.prefab` 的武器 UI `Canvas.prefab` 实例上 | `LZM` 速度、起跳速度和 Perf 标记；`GokzRuntime` 计时；`GokzPlayerFeatures` 的 `JumpCompleted` / `CommandCompleted`；`GokzProfile` 的显隐选项 |
| GOKZ 传送菜单 | `GokzHud.EnsureCheckpointMenu` 运行时创建纯文字菜单，锚定屏幕左侧垂直中部；菜单文字为英文并每 0.1 秒刷新计时和可用状态 | `gokz menu [on|off|toggle]` 控制显示；菜单开且控制台关时数字键 `1` Checkpoint、`2` Teleport、`3/4` Prev/Next CP、`5` Pause/Resume、`6` Start/Restart；没有 Undo 项 |
| 旧速度 Text | `LZM.UpdateSpeedText`，`Assets/Ridah/RidahPlayer/HUD/SpeedTextManager.prefab` 及玩家 Canvas 中 `SpeedText` | 读取 `GraphicOption.displaySpeed`，显示 XZ 水平速度 |
| 传送门准星与武器 UI | `RidahWeapons/Portal/Scripts/Crosshair.cs`、`RidahWeapons/UI/Canvas.prefab`、`RidahWeapons/Portal/Prefabs/Prefabs/CrossHair.prefab` | 门放置状态/武器 UI；需按当前 Prefab 引用确认实际实例 |

`GokzHud` 的 `speedText` 序列化引用目前为空，`EnsureUi` 会从子对象 `SpeedText` 查找，并生成缺失的信息、计时与统计 Text。`LZM.UpdateSpeedText` 也会写旧速度 Text；排查速度数字、显隐或颜色互相覆盖时，应同时检查两个写入路径和实际引用，不只修改 `GokzHud`。`GokzHud` 使用 `GokzProfile` 时，中央面板开着与底部独立速度 Text 的显示条件不同，详见 `UpdateHudText`。

该传送菜单沿用 GOKZ 高级菜单的功能顺序并按用户要求移除 Undo。SourceMod 的 Start/Restart 只请求传送到起点；本地第 6 项调用 `restart`，会传送到 LUO 当前记录的起点并立即重置/启动本地计时器。SourceMod 菜单本身不含独立计时开始命令，因此这是为本地计时流程作的适配。UI 样式、字段和行为差异见 [GAMEPLAY_AND_EVENTS.md](GAMEPLAY_AND_EVENTS.md)。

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

静态搜索当前只找到 `GraphicOption.middleWheelJump` 与 `autoBhop` 被各自 Toggle 读写；`LZM.IsWheelUp` 没有读取前者，`SourceMovementCore` 使用的是 `GokzModeSettings.autoBhop`。因此这两个旧设置与当前运动入口的连接不能按 UI 名称推断。若要让设置真正控制运动，需要先确定这是否符合 KZTimer 目标，再修改运行逻辑并验证。

## 输入重绑定与其它界面

- `RidahPlayer/RidahPlayerInput.inputactions` 定义玩家动作；`RidahUI/Input/Rebinding/RebindActionUI.cs` 是可交互重绑 UI，`RebindSaveLoad.cs` 把 override JSON 存于 PlayerPrefs 键 `rebinds`，`ResetAllBindings.cs` 清除覆盖。检查控制冲突时连同输入动作、运行时直接读键路径和控制台输入一起看。
- `RidahUI/RadialMenu/ThirdParty/LegoGame-master/.../RingMenu.cs` 用鼠标角度选择扇区，`RingElement` 可触发 `Callable` 或进入子环；这是内置在 `RidahUI` 下的第三方代码，是否在当前场景使用需核对引用。
- `RidahUI/Interactive/ARUIInteractive.cs` 与 `ARUIInteractiveUser.cs` 基于 Gameplay Ingredients 的 `Interactive`/`InteractiveUser`、SphereCollider 和射线进行悬停与交互。`RidahGameplay/Dialogue/ThirdParty/HeneGames/.../DialogueUI.cs`、`SpeakSelfUI.cs` 承担对话界面；`PlayerAction` 会触发它们。
- `RidahAudio/Scripts/Cues/SubtitleManager.cs` 显示 TMP 字幕，接收暂停/恢复消息；详细音频路径见 [RENDERING_AND_AUDIO.md](RENDERING_AND_AUDIO.md)。

改 UI 时先确认目标是场景中序列化的组件、嵌套 Prefab，还是 `Awake`/`EnsureUi` 动态生成的对象；动态对象不能只靠编辑 Prefab 修复。修改绑定要检查 PlayerPrefs 中已有 override 对测试结果的影响。
