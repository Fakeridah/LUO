# 项目地图

## 可核对的项目基线

- Unity 版本：`6000.6.8f1`，见 `ProjectSettings/ProjectVersion.txt`。
- Package 声明：`Packages/manifest.json`；其中既有 `com.unity.ai.assistant`、Input System、Cinemachine、URP 等包，也有 `file:../ExternalPackages/...` 本地依赖。这里记录的是清单内容，不代表所有包都已在另一台机器完成导入或运行验证。
- `ProjectSettings/EditorBuildSettings.asset` 中启用的场景是 `Assets/Ridah/RidahRendering/PostProcessing/Test/Test1.unity`；`Assets/Scenes/SampleScene.unity` 被列为禁用。实际当前打开的场景须向 Editor 查询。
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
| `ExternalPackages/` | `manifest.json` 引用的本地包，属于项目可复现依赖 |
| `Tools/LUOProjectMCP/` | 只读项目索引 MCP 与跨电脑安装脚本 |
| `ThirdParty/` | 本机 GOKZ 和 CS:GO 参考源码快照；被根 `.gitignore` 排除 |

## Git 与跨电脑边界

根 `.gitignore` 使用白名单：`Assets/` 只纳入 `Assets/Ridah/`，另纳入 `ExternalPackages/`、`Packages/`、`ProjectSettings/`、`Tools/`、`AGENTS.md` 和 `Docs/`。Unity 生成目录如 `Library/`、`Temp/`、`Logs/` 被排除。跨电脑打开前应先确认所需场景、Prefab、脚本及其 `.meta` 都已跟踪；单看目录存在不代表 Git 已收录。GOKZ 与 CS:GO 本机参考快照需单独准备，不是仓库内容。

## 定位资源引用

改脚本类名、组件或输入动作之前，先查 `.meta` GUID 和引用它的 Scene/Prefab。`Player.prefab` 中可见 `GokzSourceHull`、`GokzRuntime`、`GokzPlayerFeatures`、`GokzHud` 的序列化记录；是否是当前场景实际实例，向 Editor 核对。`luo_project.find_asset_references` 能帮助找静态 GUID 引用，无法证明运行时对象是否创建或被启用。
