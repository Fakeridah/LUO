# 渲染、后处理、音频与字幕

## URP 与自定义后处理链

`Packages/manifest.json` 声明 URP 包；`Assets/Ridah/RidahRendering/SceneRenderSettings/` 中有多个 Pipeline/Renderer 资源，包括 `High Universal Render Deferred.asset`。具体相机使用哪一个 Pipeline/Renderer 要查 `ProjectSettings/GraphicsSettings.asset`、Quality 设置与运行中的 Camera，不能根据某个资源文件名推断当前画面。

`RidahRendering/PostProcessing/Core/PostProcessRenderFeature.cs` 是自定义 `ScriptableRendererFeature`。它从 `PostProcessOrderConfig` 建立三个注入点：天空盒后、URP 原生后处理前、原生后处理后；`PostProcessRenderPass.cs` 从 Volume stack 读取激活组件并通过 RenderGraph 执行。`RidahRendering/PostProcessing/RidahPPConfig.asset` 在 `beforePostProcess` 列有 `BloomAndFlare`、`NoiseAndScratches`、`SSAO` 等，`High Universal Render Deferred.asset` 中 `Ridah_PostProcess` 功能为 `m_Active: 1` 且引用这个配置。**这只证明资源接线，不证明当前相机正在使用该 Renderer 或效果可见。**

| 效果/入口 | 当前代码条件 | 排查位置 |
| --- | --- | --- |
| `BloomAndFlare` | `VolumeComponent/BloomAndFlare.cs`，配置中列出 | Volume Profile 参数、Camera 后处理开关、Renderer Feature |
| `SSAO` | `VolumeComponent/SSAO.cs` 的 `IsActive()` 要求半径不为 0；渲染依赖深度/材质、Camera 与 Renderer 链 | 半径、Volume override、深度/法线、`PostProcessRenderPass` 是否执行；不能只因半径大于 0 就断定画面必有效 |
| `NoiseAndScratches` | `VolumeComponent/NoiseGrain.cs` 的 `IsActive()` 当前比较 `grainIntensityMin != 0.1f` | 默认 `grainIntensityMin` 恰为 `0.1`，即使改其它参数也可能仍被判为不活跃；再查所需 shader/纹理 |

`RidahRendering/PostProcessing/RidahVolumeProfile.asset` 包含上述 Volume 组件资源。出现“Bloom 有效、SSAO/Noise 无效”时，应按 **相机 → Renderer Feature → 配置列表 → Volume 是否激活 → 组件 `IsActive` → RenderGraph 输入/材质** 的顺序核对；本页没有在当前 Editor 重放该现象。

传送门画面另走 `RecursivePortalCamera.cs` 的递归 RenderTexture 与 `PortalApertureRendererFeature.cs` 的合成，视图模型由 `ViewModelRendererFeature.cs` 处理。后处理或 Camera FOV/近平面变化可能影响传送门显示；相关碰撞和画面入口见 [WEAPONS.md](WEAPONS.md)。

## 音频与字幕

`Assets/Ridah/RidahAudio/Scripts/AudioManager.cs` 是 Gameplay Ingredients `Manager`：按 `AudioCue` 索引播放音源，管理暂停/恢复，播放时调用 `SubtitleManager.PlaySubtitles`。`Scripts/Cues/` 还提供动画事件、Timeline Track/Clip 和 `PlayCueAction`。`SubtitleManager.cs` 用 TMP 显示字幕并监听 `PAUSE` / `UNPAUSE` 消息。

`RidahAudio/Options/AudioOption.cs` 按 `GraphicOption` 中的 `gameVolume`、`shootVolume`、`bgmVolume` 对已注册 `AudioSource` 应用音量；`ShootAudioOption`、`BGMAudioOption` 标记分类。`RidahUI/GameSettings/` 中有三个音量 Slider。当前 `BGMVolumeSlider.UpdateOptions` 和 `ShootVolumeSlider.UpdateOptions` 都写 `GraphicOption.gameVolume`，而初始化分别读取 `bgmVolume`、`shootVolume`；这是可从代码确认的读写不一致，不能只凭 UI 滑块位置判断分类音量已保存。若后续任务要求修复音量，应核对 Prefab 绑定和实际声音结果后改对应写入。

武器也直接管理自己的射击 AudioSource/VFX；GOKZ 玩家功能另通过 `GokzProfile` 保存检查点/传送/计时等音量选项。排查声音时先区分 AudioManager Cue、武器音效、`AudioOption` 分类音量和 GOKZ Profile，不要把它们视为同一条混音链。

## 2026-12-15 菜单资源导入核对

- 修正 `Assets/ExampleAssets/Shaders/2D-Unity-Experiments-master/2D-Unity-Experiments-master/Assets/Materials/BlendModes/Blend Mode.shader` 的 URP 2D include 顺序，在 `CombinedShapeLightShared.hlsl` 前加入 `Core2D.hlsl`，以提供 `SurfaceData2D` / `InputData2D` 定义。此 Shader 曾报告 `SurfaceData2D` 未识别；修复后 Unity CLI 的脚本编译状态为成功。它位于被忽略的 ExampleAssets 中，改动只针对该 shader 编译错误。
- 将 Unity Technologies SpaceshipDemo 的三个 Shader Graph 源放到 `Assets/Ridah/GameFramework/Dependencies/SpaceshipDemo/`，保留原 GUID，并增加 URP VFX 目标，令 URP 14.0.9 / Visual Effect Graph 14.0.9 能生成原 `.vfx` 引用的 `ShaderGraphVfxAsset`。原始许可和适配说明见该目录 `LICENSE.md`、`README.md`。`InteractiveButton.vfx` 与 `ARUI-BattleShip.vfx` 的最终导入后不再报告缺失 Shader Graph；Unity 仍报告两个旧 VFX 源图升级提示。
- Console 历史还包含 `FirstRoom/Level_8/URPSample/SharedAssets/Shaders/WaterCausticsDecal.shadergraph` 产生的重复 `_DECAL_NORMAL_BLEND_LOW` 关键字错误，以及 VFX 资产导入期间的 `Property (_MainTex) already exists` 记录。它们不是菜单接线；原示例地图未改。最终导入后的增量错误查询为空，Console 总计数仍保留历史记录，不能据此声称全局历史清零。

## 2026-12-16 菜单背景光照与依赖

`Assets/Ridah/GameFramework/UI/Menu/Art/MenuBackground.unity` 使用本地重新烘焙的 `LightingData.asset`。单独重烘焙会把旧彩色玻璃窗烘暗，因此 `SceneObject` 挂载 `LuoMenuLocalLightmapOverride`，通过 Inspector 引用同目录 `LegacySource/Scenes/MainMenu/MainMenu/Lightmap-0_comp_light.exr` 与 `Lightmap-0_comp_dir.png`，覆盖光照索引 0 的贴图并保留本地 renderer bake 数据。该组合已通过 MainMenu Play Mode 截图检查；八个菜单场景/Prefab 运行入口的递归 `AssetDatabase.GetDependencies` 检查均没有 `Assets/Ridah/` 以外的项目资源依赖。最终画面见本机 `Temp/UIReview/MenuFinal1280.png`。

## 2026-12-16 Windows Player 构建修复

- StandaloneWindows64 Player 构建最初发现 9 个后处理 Volume 脚本无条件引入 `UnityEditor.Rendering`。在 `Anaglyph3D.cs`、`Anti_Aliasing.cs`、`DepthOfFieldDeprecated.cs`、`EdgeDetection.cs`、`GlitchVolume.cs`、`NoiseGrain.cs`、`RidahFilmGrain.cs`、`SSAO.cs` 和 `VignetteAndChromaticAberration.cs` 中将 Editor using 限定在 `UNITY_EDITOR`；运行时 Volume 类型、序列化字段和渲染逻辑不变。
- `Resources/CubemapFog/.../CubemapFog.shader` 改用项目现有 URP `Core.hlsl`，替换缺失的 Post Processing v2 include 与旧采样辅助函数；kMotion `MotionBlur.shader` 使用 URP Fullscreen Triangle 顶点/UV函数，修复 `Attributes.positionOS` 不存在的问题。这两项 Shader 经 Unity `ShaderUtil` 检查 0 条消息，且最终 Windows Player BuildReport 成功、0 错误。
- 最终 StandaloneWindows64 BuildReport 有 886 条项目、旧插件和第三方资源警告；Editor Console ground truth 最后一次采样为 0 错误、235 条警告。没有清理 Console，也没有将警告计作零。
## LUO 主菜单的渲染设置

MainMenu 启动 `LuoGameServices` 时会加载全局设置。以前的 `LuoRuntimeRenderSettings` 克隆并替换 URP 资源，退出时再换回，切换质量级别时还会恢复各级资源。现在直接保存并修改当前 URP 资源的内存值，退出运行或程序集重载前恢复，不替换管线引用。相同质量级别不再重复调用 `SetQualityLevel`。

VFX Graph 的 `VFXLibrary.SRPChanged` 在管线类型变化时会调用 `VFXAssetManager.Build`，遍历项目的 VFX 图。旧图可能输出槽位重同步和升级警告。2026-12-16 编辑器内验证了设置应用与恢复后管线引用不变、数值恢复、资源脏标记不变。尚未运行主菜单验证退出耗时。原始图和场景未批量改写。

## 2026-12-16 图形设置的独立覆盖

`LuoRuntimeGraphicsOverrides` 仅在玩家启用独立覆盖时创建临时 URP 管线、Renderer 和特性副本。阴影低、中、高对应 1024、2048、4096 的贴图分辨率，环境光遮蔽切换已有特性。切换质量档前和退出运行时恢复原引用。此路径仍可能重建 URP 渲染器，管线类型保持 URP。

泛光通过临时全局 Volume 覆盖 Bloom 强度，沿用相机原强度，原强度为零时开启值为 1。相机需要启用后处理。退出运行和程序集重载时释放临时对象。运行时验证过覆盖值、质量切换和原资源恢复。先前关于不替换管线引用的记录适用于未启用独立覆盖的常规设置。


## 2026-12-16 定稿菜单背景

定稿画面可用时，`LuoMainMenuRuntime` 使用 MainMenu 场景内的轻量相机和音频监听器，避免加载被全屏画面遮住的旧三维背景及其特效。缺少定稿画面时仍加载旧背景。已验证场景切换、相机后处理和设置应用。首页在非 16:9 窗口中通过独立的 UI 图形延伸画面边缘，主画面保持比例。
