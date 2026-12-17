# 项目地图

## 可核对的项目基线

- Unity 版本：`6000.6.8f1`，见 `ProjectSettings/ProjectVersion.txt`。
- Package 声明：`Packages/manifest.json`；其中既有 `com.unity.ai.assistant`、Input System、Cinemachine、URP 等包，也有 `file:../ExternalPackages/...` 本地依赖。这里记录的是清单内容，不代表所有包都已在另一台机器完成导入或运行验证。
- `ProjectSettings/EditorBuildSettings.asset` 当前启用 `Assets/Ridah/GameFramework/Scenes/Bootstrap.unity`、`MainMenu.unity`、`Test_A.unity`、`Test_B.unity`、`Test_C.unity`，并保留启用的 `Assets/Ridah/RidahRendering/PostProcessing/Test/Test1.unity`；`Assets/Scenes/SampleScene.unity` 仍禁用。实际当前打开的场景须向 Editor 查询。
- 当前玩家 Prefab 路径：`Assets/Ridah/RidahPlayer/Prefabs/Player.prefab`。旧交接日志中 `Assets/Ridah/Player.prefab` 是过期路径。
- 该 Prefab 继承 `Assets/Ridah/RidahPlayer/RidahFPS.prefab`。当前序列化的 `GokzRuntime.mode: 1`，而 `GokzRuntime.cs` 中 `1 = SimpleKz`、`2 = KzTimer`；实际场景实例仍可能有覆盖值，运行时需核对。

## 主要目录与入口

| 路径 | 用途/入口 |
| --- | --- |
| `Assets/Ridah/RidahPlayer/Movement/` | `SurfCharacter.cs` 中的 `LZM`、`GokzKzTimerMovement.cs` 中的 `SourceMovementCore`、`GokzRuntime`、玩家功能和 HUD |
| `Assets/Ridah/RidahPlayer/PlayerAiming.cs` | 玩家视角、重力方向与传送眼位相关处理 |
| `Assets/Ridah/RidahPlayer/RidahPlayerInput.inputactions` | Input System 动作与绑定定义；运行时读取方式仍需结合 `LZM` 核对 |
| `Assets/Ridah/RidahWeapons/Portal/` | 传送门逻辑与渲染；运动核心也引用其碰撞/出口行为 |
| `Assets/Ridah/RidahWeapons/DecalWeapon/`、`Laser/`、`Magnet/`、`SuperPicker/` | 粒子武器、激光、磁力与独立抓取系统；玩家武器数组见 [WEAPONS.md](WEAPONS.md) |
| `Assets/Ridah/RidahRendering/` | URP、传送门相关渲染与自定义后处理资源；见 [RENDERING_AND_AUDIO.md](RENDERING_AND_AUDIO.md) |
| `Assets/Ridah/RidahGameplay/` | 场景交互和关卡逻辑；见 [GAMEPLAY_AND_EVENTS.md](GAMEPLAY_AND_EVENTS.md) |
| `Assets/Ridah/RidahUI/`、`RidahAudio/` | 界面、音频、设置界面和字幕；见 [UI_AND_SETTINGS.md](UI_AND_SETTINGS.md) |
| `Assets/Ridah/RidahSettings/` | Layer 和 FBX Importer 的 Preset 资源；实际作用取决于项目/导入器应用位置 |
| `Assets/Ridah/RidahTools/Debug/`、`Editor/`、`ScreenshotCompanion/` | 项目调试命令与命令目录、Editor 辅助工具、截图工具；控制台见 [CONSOLE.md](CONSOLE.md) |
| `Assets/Ridah/RidahGameplay/CustomTrick/`、`LevelLogic/`、`Time/` | 场景动作、关卡组件和时间逻辑，见 [GAMEPLAY_AND_EVENTS.md](GAMEPLAY_AND_EVENTS.md) |
| `Assets/Ridah/GameFramework/` | 新增游戏目录、存档/全局设置、数据驱动 UI、场景运行组件及 Bootstrap、MainMenu、Test_A/B/C；实施细节见 [GAME_FRAMEWORK_CHECKLIST.md](GAME_FRAMEWORK_CHECKLIST.md) |
| `ExternalPackages/` | `manifest.json` 引用的本地包，属于项目可复现依赖 |
| `Tools/LUOProjectMCP/` | 只读项目索引 MCP 与跨电脑安装脚本 |
| `ThirdParty/` | 本机 GOKZ 和 CS:GO 参考源码快照；被根 `.gitignore` 排除 |

## 游戏框架入口与测试图

- `Assets/Ridah/GameFramework/Resources/LuoGameCatalog.asset` 是四层目录数据源；现有两类主题、三张可玩流程测试图和一个未发布占位。编号与显示名称不是进度主键，存档使用稳定 ID。
- `Bootstrap.unity` 创建 `LuoGameServices`。该服务和由它创建的 UI/EventSystem 进入 `DontDestroyOnLoad`；内容切换完成后，框架把 Bootstrap 锚点场景再次以 additive 方式载入，保持当前内容场景为 Active Scene。
- `LuoGameServices` 使用 Gameplay Ingredients `LevelStreamingManager` 读取真实加载进度。`Replace` 调用的 `sceneToActivate` 必须和待加载完整资产路径相同；目标场景成为活动场景后才读取/写入该图的 `GokzProfile`。
- `MainMenu.unity` 是数据驱动菜单入口。`Test_A/B/C.unity` 都实例化现有 `Assets/Ridah/RidahPlayer/Prefabs/Player.prefab`，包含安全地面、出生点、关卡 ID 与完成触发器；A 另外有存档检查点并临时强制抗锯齿。Unity Editor 静态结构审计看到的三个 `GokzRuntime.mode` 都是序列化值 `1 = SimpleKz`，没有覆盖运动规则。
- `LuoGameUI` 在常驻 UI 下实例化 `Resources/Menu/LuoMenuShell.prefab`；`UI/Menu/Scripts/LuoMenuPrefabView.cs` 绑定旧版布局与分类/章节/横向关卡数据，`UI/Menu/Prefabs/LegacyUtilityPages.prefab` 提供图鉴和记录页。设置由旧 Options 分页视觉与 `LuoLegacySettingsPanel.cs` 适配现有设置草稿。`MenuBackground.unity` 用本地光照贴图和 `LuoMenuLocalLightmapOverride` 保留旧彩色玻璃外观；当前菜单运行依赖闭包已核对为 `Assets/Ridah/` 内资源。可编辑层级与验证边界见 `Docs~/MENU_INTEGRATION_CHECKLIST.md`。
- 用 `Tools/BuildLuoFrameworkAssets.cs` 经 Unity CLI 重建生成资源或运行 Editor 结构审计。脚本保存并恢复 Editor 原场景集合；当前 Editor 打开的 `FirstRoom.unity` 保持加载、活动且未修改。

上述目录/场景数据已由 Unity Editor 结构审计核对。2026-12-15 通过当前连接的 Unity CLI 实测菜单入口、A/B/C 加载、暂停、结算与返回；2026-12-16 验证了本地背景贴图覆盖和菜单依赖闭包。范围和截图记录见 [菜单整合清单](../Assets/Ridah/GameFramework/Docs~/MENU_INTEGRATION_CHECKLIST.md)。这不等于 GOKZ Profile 全字段读写、所有输入设备、超宽屏或干净检出均已验证。

## Git 与跨电脑边界

根 `.gitignore` 使用白名单：`Assets/` 只纳入 `Assets/Ridah/`，另纳入 `ExternalPackages/`、`Packages/`、`ProjectSettings/`、`Tools/`、`AGENTS.md` 和 `Docs/`。Unity 生成目录如 `Library/`、`Temp/`、`Logs/` 被排除。跨电脑打开前应先确认所需场景、Prefab、脚本及其 `.meta` 都已跟踪；单看目录存在不代表 Git 已收录。GOKZ 与 CS:GO 本机参考快照需单独准备，不是仓库内容。

## 定位资源引用

改脚本类名、组件或输入动作之前，先查 `.meta` GUID 和引用它的 Scene/Prefab。`Player.prefab` 中可见 `GokzSourceHull`、`GokzRuntime`、`GokzPlayerFeatures`、`GokzHud` 的序列化记录；是否是当前场景实际实例，向 Editor 核对。`luo_project.find_asset_references` 能帮助找静态 GUID 引用，无法证明运行时对象是否创建或被启用。
