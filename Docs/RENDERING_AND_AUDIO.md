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
