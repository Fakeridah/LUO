# 菜单整合基线

2026-12-15 · M01 静态基线。开始实施前读取项目、场景、目录和旧设置，没有重建目录或测试关卡。

## 工作区与入口

- 项目当前由 Unity CLI 连接到 Unity `6000.6.8f1`。开始记录时打开的活动场景是 `Assets/Ridah/GameFramework/Scenes/MainMenu.unity`，未修改，只有一个根对象。Play Mode 已停止。
- 该场景的运行入口是 `LuoMainMenuRuntime`。GameFramework 的 Bootstrap、MainMenu、Test_A、Test_B、Test_C 均在当前构建列表。入口与场景 GUID 保持原样。
- 开始实施前工作区已有大量运动、UI、文档、构建列表和 GameFramework 修改。Unity 菜单场景当时为干净状态。逐项清单保存在 `Temp/restore/menu-integration-20261215/git-status-before-implementation.txt`，恢复副本也在该目录。实施中不得覆盖或清理这些已有修改。
- 旧菜单文件位于根 `Assets/Scenes/`、`Assets/Models/`、`Assets/Materials/` 与 `Assets/VFX/`，被根 `.gitignore` 的 `Assets/*` 规则忽略。原件只读。旧主场景 GUID 为 `7358258b3f977864f87db0d8e4601341`，旧背景 Prefab GUID 为 `fe7ceaeadba012c4ba9341c435ce03ac`。

## 目录与关卡

目录仍是 `Assets/Ridah/GameFramework/Resources/LuoGameCatalog.asset`，schema 1，含两个分类、两个章节、三个可玩测试关和一个未发布占位。

| 分类 / 章节 | 关卡 ID | 场景 | 状态 |
| --- | --- | --- | --- |
| `render.space` 坐标空间与变换 / `render.space.start-and-recovery` 起点与恢复 | `test.coordinate.start` | `Assets/Ridah/GameFramework/Scenes/Test_A.unity` | 已发布 |
| 同上 | `test.coordinate.checkpoint` | `Assets/Ridah/GameFramework/Scenes/Test_B.unity` | 已发布 |
| `render.sampling` 采样与抗锯齿 / `render.sampling.lifecycle` 完成与存档 | `test.progress.finish` | `Assets/Ridah/GameFramework/Scenes/Test_C.unity` | 已发布 |
| `render.sampling` / `render.sampling.visualization-placeholder` 采样可视化 | `render.sampling.visualization-placeholder` | 空 | 未发布 |

稳定 ID、原顺序、场景路径、完成规则和进度文档不在菜单整合中编辑。

## 旧菜单结构

通过 Unity Editor 预览读取 `Assets/Scenes/MainMenu/MainMenu.unity`。旧场景有十个根对象。其场景 UI 有主菜单、设置、存档/重绑定对象、EventSystem 和旧按钮事件。`SceneObject` 下含 MainHouse、MainMenuScene、MainCloud、Galaxy、CyberLine、灯光和 Volume。`ViewCamera` 带 Camera、AudioListener、URP 相机选项。

旧主页按钮为 Start、Tutorial、Options、Load、Exit。旧设置按 Audio、Control、Graph 分页。旧关卡滚动 Prefab 为 `Assets/Scenes/LevelScroll.prefab`，用被忽略的 Simple Scroll-Snap 插件和 Level1–Level10 固定示例卡。旧根资源不能复制整目录或把旧消息和加载事件带进新入口。

旧背景 `SceneObject` 与相机的 Unity 依赖扫描得到 46 项，分布在旧 Materials、Models、VFX 和 Volume Profile。复制副本时需分配新 GUID，并检查每层材质、纹理、模型、特效和场景设置引用。旧 Lightmap、Reflection Probe 与 UI 资产须分别判断用途。

## 设置基线与并入范围

当前 GameFramework 设置通过 `LuoGlobalSettingsData` 草稿编辑，并在 Apply 写入 `LUO.GameFramework.Settings.v3`，读取 v2/v1 与旧字段作兼容。已有质量、分辨率、全屏、VSync、质量抗锯齿、灵敏度、主/BGM/效果音量、速度/计时/HUD、提示、字幕、自动保存、辅助、语言和输入重绑定。

旧 `Assets/Scenes/Options.prefab` 还包含帧率上限、刷新率、各向异性、URP 抗锯齿、升频方式、动态渲染比例、WASD/IJKL/ZQSD、速度字号、AutoBhop、WheelUpJump 和音量控件。新版外观使用旧分页与控件，并经新草稿/Apply/Cancel 适配层同步旧 `GraphicOption`、`SpaceshipOptions`、`URPCameraOption` 和 `PlayerPrefs` 字段；BGM 与射击音量分别回写各自键。当前 LUO 玩家运动不读取旧 `GraphicOption.autoBhop` 与 `middleWheelJump`，设置页保留其偏好值，但不宣称影响当前运动。

## 文字与当前视图

`LuoGameUI` 原先在运行时创建整套 Canvas，并使用排序 100 的 Overlay，底层含不透明全屏背景。`Render()` 会清空 `body` 子对象，因此固定 Prefab 必须挂到独立视图根。

此前的无字运行错误来自 `MakeLegacyText` 使用 Unity 6.6 已废弃的内置字体路径 `Arial.ttf`，中断 `LuoGameUI.Awake()`，`Render()` 因而未执行。当前代码已改为 `LegacyRuntime.ttf`，TMP 使用 SIMKAI 动态中文回退。中文可见的当前主页截图在本机 `Temp/UIReview/LatestMainMenuFinal2.png`；新旧并排同机位证据仍缺。

## 实施与运行结果（2026-12-15）

- 旧 MainMenu 3D 背景、主页排布、选关横向卡片和旧 Options 分页外观已制作成 Inspector 可编辑 Prefab，并连接现有 GameFramework 目录、设置、图鉴、记录与场景加载服务。代码/Prefabs 路径见 `MENU_INTEGRATION_CHECKLIST.md` 的当前执行状态。
- 通过 Unity CLI 实测主页、分类/章节/卡片、设置从主页及暂停进入、草稿取消、A/B/C 加载、暂停/恢复、结算和返回。截图位于被忽略的 `Temp/UIReview/`，只作为本机证据。
- A/B/C 与未发布占位数据保持原 stable ID 和场景映射。运行流程后 `Progress.json` 与测试前的 SHA256 一致；没有清空用户存档。
- Unity CLI 报告 `compilationFailed=false`、`compiling=false`。最终 ARUI VFX 重导入后缺失 Graph 错误增量为 0；Console 仍保存此前错误历史，另见 `Docs/RENDERING_AND_AUDIO.md`。
- 旧 Options 设置页中英切换已在 Play Mode 验证：全屏、质量、抗锯齿和帧率选项随语言即时更新；项目质量档 `Performant / Balanced / High Fidelity` 映射为 `性能优先 / 均衡 / 高保真`。测试截图为 `Temp/UIReview/LegacySettingsEnglishVerified1280.png` 和 `LegacySettingsChineseVerified1280.png`。没有应用草稿，`PlayerPrefs` 与进度存档未因该测试写入。

## 菜单背景本地化修复（2026-12-16）

- 对 `MainMenu.unity`、`MenuBackground.unity`、菜单 Shell 与五个页面 Prefab 做 Unity `AssetDatabase.GetDependencies` 递归检查，依赖均位于 `Assets/Ridah/`。旧灯光数据直接套用会引用 `Assets/Scenes/` 下的贴图；背景场景现在使用本地烘焙的 `LightingData.asset`，并在 `SceneObject` 上挂载 `LuoMenuLocalLightmapOverride`，将旧背景的本地复制光照/方向贴图绑定到光照索引 0。
- Play Mode 实测该组合恢复旧版彩色玻璃背景，同时保留中文主菜单文字；最终画面见 `Temp/UIReview/MenuFinal1280.png`。没有修改 `Assets/Scenes/` 原件、目录、玩家或存档。
- 最终 Unity CLI 编译状态成功。Editor Console ground truth 最后一次采样（05:13 CST）为 0 错误、235 条警告；StandaloneWindows64 Player 构建成功，BuildReport 为 0 错误、886 条警告。Play Mode 已停止，活动 MainMenu 场景 `isDirty=false`。Console 未清理。

## 尚缺的对照与回归证据

- 旧主页运行截图和旧横滑卡片运行截图尚未保存。
- 旧选项页各个 inactive 分页的运行态截图尚未保存。
- 缺少旧/新版同机位截图及 2560×1080 对照；中英切换、输入设备矩阵、加载失败恢复、冷启动与构建字体仍待测。不得清空 PlayerPrefs、Progress.json 或旧存档来造基线。
