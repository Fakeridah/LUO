# 运行时控制台与 GOKZ 命令

本页依据当前代码，包括工作区未提交的 `GokzConsoleCommand.cs`、`GokzPlayerFeatures.cs`、`GokzRuntime.cs` 和 `GokzHud.cs`。这是代码行为清单，本次未在 Play Mode 逐条执行命令。

## 启动与调用链

1. `ExternalPackages/net.peeweek.console/Console/ConsoleUtility.cs` 用 `RuntimeInitializeOnLoadMethod` 从 `Resources` 加载控制台 Prefab，实例化并 `DontDestroyOnLoad`。当前包同时包含旧输入和新 Input System 实现；默认键值均为 Backquote（通常显示为 `~`/反引号），实际以所加载 Prefab 为准。
2. 包内 `Console.cs` 通过带 `AutoRegisterConsoleCommand` 的 `IConsoleCommand` 类型反射注册命令和别名。`Assets/Ridah/RidahPlayer/Movement/GokzConsoleCommand.cs` 注册主命令 `gokz`，将参数交给 `GokzPlayerFeatures.Instance.ExecuteCommand`，再把 `LastCommandResult` 写入控制台。`RidahTools/Debug/Runtime/ConsoleCommandCatalog.cs` 可在注册前按资源配置重命名命令。
3. `GokzPlayerFeatures.cs` 分派到 `GokzRuntime` 的计时/检查点/模式、`GokzProfile` 的显示设置、自己的涂鸦/测距/回放。成功或失败都会发 `CommandCompleted`；`GokzHud` 订阅并临时显示反馈。`gokz help` 可看包内帮助字符串。

直接别名由 `GokzConsoleCommand.DirectAliases` 注册，例如 `cp` 等价于 `gokz cp`。`+paint` / `-paint` 虽在 `ExecuteCommand` 中处理，但当前不在直接别名数组中；从控制台使用时应写 `gokz +paint` / `gokz -paint`。不要只凭内部处理函数推断存在裸命令别名。

## 当前命令目录

| 命令/别名 | 接收者与作用 | 关键条件 |
| --- | --- | --- |
| `start`、`stop`、`gokz pause`、`resume` | `GokzRuntime` 开始、停止、暂停、恢复计时 | 暂停可能受 `antiPause` 阻止；全局 `pause` 属于包内 `time pause` |
| `startpos` / `returnstart`、`restart` | 返回起点、重启当前 course | 需要玩家；`restart` 重新开始计时 |
| `cp` / `checkpoint`、`tp` / `teleport`、`prev`、`next` | 创建、读取及浏览检查点；没有 Undo 命令 | 创建要求在地面或梯子上；计时运行时受 `antiCheckpoint` 限制，并避开当前 bhop teleport 区和 teleport 触发后的 0.15 秒窗口。读取不要求落地 |
| `saveloc`、`loadloc` | 保存/读取位置、旋转和速度 | `loadloc` 需要有效存点 |
| `measure1`、`measure2`、`measure` | 取两点并按 HU 报告距离 | 测量点取 `player.transform.position` |
| `mode vanilla\|simplekz\|kztimer` | 调 `GokzRuntime.SetMode` | 另接受 `vnl`、`skz`、`kzt`；改模式会影响下一 tick 运动 |
| `replay start\|stop\|save` | 本地录制和保存回放 | `save` 要有可保存的 clip |
| `menu [on\|off\|toggle]` | 打开/关闭英文 GOKZ teleport menu | 左侧中部；数字键 `1`–`6` 只在菜单打开且 Console 关闭时生效，功能见 [UI_AND_SETTINGS.md](UI_AND_SETTINGS.md) |
| `paint`、`sm_paint`、`paint options`、`paint color <name>`、`paint size <small\|medium\|big>`、`paint clear` | 视线涂鸦、设置颜色/大小、清除当前痕迹 | 颜色在 `GokzPlayerFeatures.PaintColorNames`；P 键持续绘制另走输入路径 |
| `speed` / `sm_speed [on\|off\|toggle]` | 切换 `GokzProfile.SpeedText` | 影响 GOKZ HUD；旧 `GraphicOption.displaySpeed` 是另一设置 |
| `options` / `sm_options <speed\|keys\|deadstrafe\|jumpstats\|strafe> [on\|off\|toggle]` | 查询或修改 HUD 选项 | `GokzProfile` 保存到按场景路径区分的 PlayerPrefs |
| `jso` / `sm_jso [jumpstats\|strafe] [on\|off\|toggle]` | 查询或修改跳跃统计显示 | 内部转到 `sm_options` 处理 |

包内其它命令在 `ExternalPackages/net.peeweek.console/Console/CommandLibrary/`：`time`（别名 `pause`、`unpause`、`scale`）、`screen`（`resolution`、`fullscreen`）、`physics`（`gravity`）、`stat`、`screenshot`、`exit`（`quit`）；`Console.cs` 还定义帮助命令。新增裸别名前先搜索包内命令，避免与现有全局别名重名。

项目自己的其它自动注册命令在 `Assets/Ridah/RidahTools/Debug/Framework/`：`scene list/load/add/unload` 管场景，`pov [index]` 切调试视角，`send <message>` 进入 Gameplay Ingredients `Messager`，`upsampling-debug` 切调试面板，`clearprefs` 清空全部 PlayerPrefs（会影响设置/存档，执行前确认需求）。这些是独立主命令，不属于 `gokz` 子命令。

`Assets/Ridah/RidahTools/Debug/Editor/ConsoleCommandCatalogWindow.cs` 提供菜单 `Tools/LUO/Console Command Catalog`，可创建/编辑 `Assets/Resources/LUOConsoleCommandCatalog.asset`；运行时代码从 `Resources` 加载它并包装命令名。当前静态扫描未找到这个 `.asset`，且根 `.gitignore` 只收录 `Assets/Ridah/`，因此**不要假定另一台电脑已有命令重命名配置**。若要持久化目录配置，需把资源放到可跟踪位置并连同 `.meta` 提交，再检查 `Resources.Load` 路径。

## 控制台打开时的输入路径

`Console.onConsoleToggle` 被 `LZM.HandleConsoleToggle` 订阅：打开时保存原先 `PlayerInput` 活跃状态、停用输入并清空缓存按键；关闭时按原状态恢复。`WeaponController.Update`、`PortalPlacement.Update`、`GokzPlayerFeatures.PollPaintControls` 和 `SuperEnginal` 各自检查 `LZM.ConsoleInputBlocked`。**不是所有武器都只由基类门控**：`LaserWeapon`、`MagnetGun` 有自己的 `Update` / `FixedUpdate` 和直接鼠标读取，诊断控制台开着仍能作用时要检查这些路径。`Assets/Ridah/RidahGameplay/CustomTrick/Events/ConsoleToggleEvent.cs` 还把开关事件转为 Gameplay Ingredients 的 `Callable`。

## 诊断顺序

控制台不出现时查 `Resources/Default_Console_NewInputSystem.prefab`、输入后端定义和包内 `ConsoleUtility`；命令不出现时查反射注册和别名冲突；命令无效果时查 `GokzPlayerFeatures.Instance`、`GokzRuntime.Instance`、`GokzProfile.Instance` 与当前场景玩家。不要把控制台包的 `time pause` 与 GOKZ 计时暂停混为一谈。
