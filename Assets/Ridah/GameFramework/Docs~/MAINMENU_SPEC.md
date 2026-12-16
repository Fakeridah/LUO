# LUO MainMenu 功能、配置与旧脚本接线清单

> 新一轮实施请先读 [菜单视觉定稿与 Unity 实施清单](MENU_UI_HANDOFF.md)。首页和内页外观以该文的两张定稿为准，本文保留功能与旧脚本接线参考。

2026-12-15 · 给 6luna 的实施说明 · 本文保留原设计范围；同日已完成的菜单实现和有限运行结果见 [菜单整合清单](MENU_INTEGRATION_CHECKLIST.md)。本文中的 S01–S10 是更广的产品验收范围，不应把已有菜单实现误判为全部通过。

当前接线：旧版 MainMenu 背景、布局、横向卡片及 Options 分页由可编辑 Prefab 呈现；设置、图鉴和记录接入现有数据与存储服务。主页、选关、设置、图鉴、记录及 A/B/C 基本运行流程已用 Unity CLI 检查。StandaloneWindows64 Player 构建已通过且 0 错误；S01–S10 的全部兼容键、语言/输入矩阵、冷启动、宽屏和干净检出仍未完成验收。不要重复运行旧资源生成器或把规划表中的 P1/P2 扩展写成已实现。

## 直接交接

> 阅读 AGENTS.md、本文、同目录 MENU_INTEGRATION_CHECKLIST.md 和 Docs/UI_AND_SETTINGS.md。先核对已有实现，再按 S01–S10 补齐 MainMenu。使用我原来 Main、LevelScroll、Options 的视觉与旧脚本，实现真正的组件复用。保留现有 GameFramework 的关卡、设置、图鉴、进度与加载功能。所有新增项目资源和脚本放在 Assets/Ridah/ 下。只改独立菜单副本和必要接线，不覆盖旧场景、原始 Prefab、已有地图、运动规则或玩家存档。不要一键重建菜单或目录。每项交付附实际脚本绑定、运行验证或待测说明，回填文末记录。

**优先顺序**：本清单细化旧版脚本复用及功能范围；[菜单整合清单](MENU_INTEGRATION_CHECKLIST.md) 继续负责视觉基准、资产边界与回归。旧版单关卡片、横向吸附和 GPI 编辑方式都保留。选择关卡仍然使用现有四层目录。新增项分为 P0 必须保住的原功能、P1 补全、P2 可选扩展。不要为满足字段数量产生无实际效果的开关。

## 1　现状与接线约定

| 现有位置 | 已核对的静态事实 | 本次处理 |
| --- | --- | --- |
| [UI/Menu/Prefabs](../UI/Menu/Prefabs) | 已有 HomeView、ChapterBrowserView、LevelCard、SettingsView；另有 UI/Menu/Art/MenuBackground.unity | 先查实际场景和 Prefab 实例，用现有成果继续做。不能依据文件名推断页面已接入 |
| [LegacyMenuPrefabBuilder.cs](../UI/Menu/Editor/LegacyMenuPrefabBuilder.cs) | RemoveNonVisualBehaviours 会移除多数原脚本，ClearAllUiPersistentCalls 会清除控件持久回调 | 禁止用旧生成流程覆盖手工接线。若保留生成入口，改为只对新副本运行，明确列出保留组件、移除事件和变化预览 |
| [LuoLegacySettingsPanel.cs](../UI/Menu/Scripts/LuoLegacySettingsPanel.cs) | 通过节点名查找控件并统一绑定。旧 Options 直接引用的多个设置脚本在当前 SettingsView 序列化文本中未找到直接引用 | 查嵌套实例与运行组件。优先恢复原 MonoBehaviour，每恢复一行就取消面板对该行的重复监听。关键引用改为可拖拽的序列化字段 |
| [LuoGameUI.cs](../LuoGameUI.cs)、[LuoMenuPrefabView.cs](../UI/Menu/Scripts/LuoMenuPrefabView.cs) | 已有菜单、选章、设置视图和导航方法。图鉴、记录、进入设置等仍有运行时建控件路径 | 保留查询、导航、确认、输入焦点。把布局交给 Inspector 可编辑的 Prefab，动态部分只实例化条目模板 |
| [LuoGameCatalog.cs](../LuoGameCatalog.cs)、[目录资源](../Resources/LuoGameCatalog.asset) | Category → Chapter → Level；当前有 2 类、2 章、3 个测试场景和 1 个未发布占位 | 继续按 stableId 关联。扩展字段可选且默认继承。不能用新模板重填旧目录 |
| [LuoProgressAndSettings.cs](../LuoProgressAndSettings.cs) | 现有全局偏好、旧键兼容、进度与收藏；Recent 最多 50 项 | 继续使用原存储和旧键。新增持久字段要有版本兼容、缺省值、旧数据读取与回退测试 |

### 旧脚本复用方式（P0）

1. 在 Ridah 下的菜单副本中，用旧 GPI 的 StateMachine、SetStateAction、Button.onClick、Callable 组织 Main、LevelScroll、Options 的本地显隐和过渡。点击由一个桥接动作提交给现有菜单导航，页面变化后再同步本地状态。返回栈、暂停、加载只由 LuoGameUI / LuoGameServices 管；同步页面时不得再次发起导航。
2. 旧场景里的 StartLevel1…N、StartGame、StartTutorial、旧 OnAwake 自动加载和独立存档管理器不接入新入口。每张卡绑定 levelId，同一按钮只有一条有效开始链。保留 GPI 执行机制，取消硬编码目标。旧数据导入继续走 UnlockedLevelAction 与现有 ImportLegacyCompletion，完成标记从当前进度读取。
3. 旧控件脚本留在原路径，保持类名、GUID 与序列化字段。为 Ridah 自有脚本增加可选的“菜单草稿”读写入口。接入该入口时只修改草稿，未接入的旧场景保持原有调用方式。外部包通过现有 GameOption 接口或薄适配器接入，不能复制另一份同名类。注意包与 Assembly-CSharp 的引用方向。
4. 旧脚本有在 OnEnable 初始化并立即写 PlayerPrefs 的行为。先注入上下文再启用；初始化使用 SetValueWithoutNotify、SetIsOnWithoutNotify 等，无须写回。对会自动提交且无法切换草稿的包组件，保留其选项后端，单独适配 UI 事件。列明未直接挂载的脚本与原因，不能仅复制旧造型就标记复用完成。
5. 统一事务：打开读取当前值 → 修改草稿 → 应用一次 → 同步旧键并刷新实际对象。返回或取消丢弃草稿，撤销实时试听和预览。默认值、重置当前分类和重置全部均先作用于草稿。一个控件只能有一个写入者，禁止旧脚本、Inspector 回调、LuoLegacySettingsPanel 三路同时写。

## 2　玩家可见的页面（P0）

| 入口 | 内容、按钮和返回规则 |
| --- | --- |
| 主菜单 | 旧场景背景、标题、继续游戏、章节选择、渲染图鉴、游戏记录、游戏设置、关于、退出确认。无有效存档时禁用继续，默认聚焦章节选择 |
| 继续游戏 | 显示最近关卡名称、章节、预览、可恢复起点。继续前复核发布、前置、场景与检查点。恢复点失效提示从起点开始；场景不可用返回目录，不清档 |
| 章节选择 | 分类侧栏 → 当前分类的章节栏 → 当前章节旧式横向卡片。左右、拖拽、上一张、下一张只切选择。单关不显示多余翻页。切章和返回按 ID 恢复位置 |
| 关卡详情 | 封面、编号、中英文名、简介、技术标签、难度、预计时间、完成状态、最佳、上次用时、前置与锁定原因。开始、进入设置、收藏、查看图鉴、返回 |
| 进入设置 | 用该关权限过滤选项，显示临时渲染要求和锁定原因。直接开始走默认配置；配置后开始携带本次选项 |
| 渲染图鉴 | 分类、搜索、筛选、条目详情、关联关卡、返回。保留搜索条件、焦点与滚动位置 |
| 游戏记录 | 总览、全部记录、最近游玩、收藏、单关详情、定位到关卡。历史记录不因列表截断而消失 |
| 游戏设置 | 沿用旧 GraphicPanel、ControlPanel、AudioPanel。分组扩展 HUD、语言与辅助、存档。主菜单和暂停页打开同一套设置，关闭时回到各自来源 |
| 关于与退出 | 版本、制作信息、鸣谢、第三方说明。退出弹窗默认选取消；保存失败允许返回或重试 |
| 通用覆盖层 | 加载图、进度、错误与重试、通知、确认、按键捕获、字幕。覆盖层显示期间屏蔽下层按钮。暂停、结算、技术说明沿用现有流程 |

## 3　作者在 Inspector 配置的内容

### 3.1 菜单本身

建议新增可选的 MainMenuProfile，挂在现有菜单视图。只保存表现和引用，不保存玩家进度。

| 分组 | 字段 |
| --- | --- |
| 背景 | 背景场景或 Prefab、菜单相机、灯光、Volume、背景静图、遮罩透明度、低画质回退、动态背景开关 |
| 布局 | Logo、标题位置、主按钮次序、默认焦点、各页 Prefab、返回与确认控件、键盘与手柄导航关系 |
| 字体 | 中英文字体和回退、标题/正文/按钮/提示字号、行距、长标题换行与省略策略、禁用态对比度 |
| 横向卡片 | 封面比例、间距、边卡缩放/旋转/透明度、吸附时间、拖拽阈值、首尾行为、页码、状态图标、缺图替代 |
| 声音与反馈 | 菜单 BGM、淡入淡出、焦点、点击、取消、翻页、锁定、提示音；减少动态效果时切为即时或短淡入 |

### 3.2 分类、章节与每关（沿用 LuoGameCatalog）

以下“已有”指已存在字段或类型，具体读取方要验收。字段仅由作者编辑，玩家无需填写内部 ID 或路径。

| 分组 | 已有字段 | 编辑与显示要求 |
| --- | --- | --- |
| 三层共用身份 | stableId、displayNumber、nameZh、nameEn、sortOrder | ID 唯一且发布后稳定。编号可重排，改名不丢档。中英文互相兜底，缺标题在编辑器报错 |
| 三层共用介绍 | descriptionZh、descriptionEn、previewImage | 分类、章节、关卡各有简介与封面。缺图回退到上级或编号底图；不要给所有关卡复用写死的 Level1 标题 |
| 发布与解锁 | status、prerequisiteIds | Published、Development、Unpublished。检查重复 ID、无效前置和循环引用。父级和本级可用性一致，锁定显示人类可读原因 |
| 层级 | categories、chapters、levels | 同一章节支持零到多关。空章节显示待开放。按 sortOrder 排序，同序保持确定性。分类和章节的完成度按已发布可计完成的子关统计 |
| 关卡定位 | scenePath、playerPrefab、startPointId、checkpointIds | 推荐 Inspector 选场景再同步路径。校验构建列表、场景内关卡 ID、出生点和检查点唯一性。场景已有玩家时不得重复生成 |
| 卡片与加载 | difficulty、estimatedDurationSeconds、loadingBackground | 难度未评级至专家，时长以秒存储，零表示未填写。加载背景回退到预览图；未知时间显示“—” |
| 搜索与技术说明 | searchAliases、technicalNotesZh、technicalNotesEn | 中文、英文、缩写、别名、原技术编号可搜。正文供进入设置、游玩中技术页和图鉴复用 |
| 旧关卡兼容 | legacyCompletionNames | 只录入经过核对的旧名称或消息别名。不能按 Level1、Level2 的序号自动对应测试关 |
| 游玩规则 | allowedModes、overrideMovementMode、movementMode | 首版开放标准模式。学习、挑战、自由、开发只在逻辑完成后开放。默认不覆盖玩家运动模式，不修改移动算法 |
| 渲染覆盖 | forceAntiAliasing、forcedAntiAliasing | 当前写入 QualitySettings.antiAliasing。与相机后处理 AA 分开；不支持时提示并记录，不能宣称已生效 |
| HUD | overrideTimerHud / showTimerHud、overrideSpeedHud / showSpeedHud、overrideMovementDataHud / showMovementData、overrideTips / showTips | 每项支持继承或关卡强制值；强制时显示原因。不要假设显示开关能启动或暂停实际计时 |
| 本次修改权限 | allowTimerHudSetting、allowSpeedHudSetting、allowMovementDataSetting、allowTipsSetting、allowAutoSaveSetting | 禁止修改时沿用有效值；允许时仅影响本次进入 |
| 保存与成绩 | saveCheckpoints、saveCompletion、recordBestTime | 检查点、完成、最佳成绩分别开关。明确不保存完成状态的关卡如何参与解锁与进度，避免形成无法满足的前置 |

### 3.3 新增的可选关卡配置（P1）

采用可复用的 Profile 或按 stableId 查找的补充资源，已有条目不挂资源时保持原行为。新增内容不得要求重录旧目录。

| 配置 | 作者可填内容 | 限制 |
| --- | --- | --- |
| LevelRenderProfile | Renderer 选择、Volume Profile、相机 AA、MSAA、渲染比例、阴影、后处理总开关、Bloom、AO、景深、运动模糊、雾、曝光、色调映射、深度/不透明纹理需求 | 按参数定义继承、建议默认或强制及原因。仅开放已验证有消费者的项目。使用运行时实例，不改共享 URP 资产和原场景资源 |
| LevelAudioProfile | 关卡 BGM、环境音、循环、进入/退出淡变、暂停衰减、完成提示、字幕轨、局部增益 | 关卡控制播放素材和相对响度，始终遵守玩家静音与分类音量 |
| LevelPresentation | 加载提示、关卡标题卡、备用封面、技术标签、关联图鉴 ID、检查点中英文显示名、完成提示 | 只展示有内容的字段，支持一章多关和一关多个技术点 |
| 进度扩展 | 可计成绩条件、完成时间戳、最后有效检查点、按模式分开记录 | 先核对现有存档。当前只有一个 currentCheckpointId，不能把它展示成各关独立恢复点。需要独立恢复时另做迁移 |

## 4　进入关卡前，玩家能设置什么

| 选项 | 来源与行为 |
| --- | --- |
| 模式 | 只展示本关允许且已实现的模式。只有标准时显示说明即可 |
| 起点 | 默认起点、确实可用的检查点、有效继续点。已配置 ID 与玩家已获准使用的点分开核对；调试起点不混入普通选择 |
| 技术说明与提示 | 查看本关技术说明；操作提示可按权限开关。单独的技术说明自动弹出开关属于新增项 |
| HUD | 计时、速度、移动数据，每项可以继承全局、开启或关闭。关卡强制项只读 |
| 自动保存 | 使用全局值或本次值，受关卡保存权限限制。分别说明检查点、完成与成绩会保存什么 |
| 本关画面与声音 | 摘要列出本关必须启用的渲染效果、临时限制和声音提示。全局音量和语言仍在游戏设置中修改 |
| 操作 | 恢复本关默认、取消、开始。取消不写偏好。开始调用现有 StartLevel 重载，交给 LuoLevelSessionOptions；切换关卡不得沿用别关草稿 |

生效顺序为 **本关强制 → 允许的本次选择 → 玩家全局偏好 → 项目默认**。普通关卡不能强制解除静音、修改存档或覆盖无障碍设置。返回、失败、重试、A→B 直切均先撤销旧临时状态，再根据最新偏好计算。默认不改现有关卡玩法与成绩判定。

## 5　全局设置与旧脚本逐项对照

旧版入口为 [RidahUI/GameSettings](../../RidahUI/GameSettings)、[Input/Rebinding](../../RidahUI/Input/Rebinding)、[RidahRendering/URP/Options](../../RidahRendering/URP/Options)、[RidahAudio/Options](../../RidahAudio/Options)、[Game Options 选项包](../../../../ExternalPackages/net.peeweek.game-options/RuntimeSBWY/Core)。保留原包引用，新增代码只放在 Ridah 下。以下按脚本类名列举，注意部分文件名不同。名称存在不等于已挂载或生效。

### 5.1 显示和渲染

| 选项 / 控件 | 复用旧脚本与字段 | 实施要求 |
| --- | --- | --- |
| P0 窗口模式 / 下拉 | DropDownFullScreenMode → GraphicOption / fullscreenMode | 按平台列独占全屏、全屏窗口、最大化、窗口，按枚举值绑定，不能用翻译后的字符串回写 |
| P0 分辨率 / 下拉 | DropDownResolution → resolutionWidth、resolutionHeight | 取设备支持的组合并去重。切换后限时确认，超时还原可用配置，保留原窗口模式 |
| P0 刷新率 / 下拉 | DropDownRefreshRate 或 CustomDownRefreshRate → legacyRefreshRate | 按所选分辨率联动。两种实现择一，检查 CustomDropDownRefreshRate.cs 的组件可挂载性，不直接解析带 Hz 的显示字符串 |
| P0 垂直同步 / 开关 | ToggleVSync → vSync | 同步开启时说明帧率上限的限制，切回时保留用户上限 |
| P0 帧率上限 / 下拉 | DropDownTargetFramerate → legacyTargetFrameRate | 不限、30、60、90、120、144、165、240、360。沿用 -1 表示不限 |
| P0 画质预设 / 下拉 | DropDownQuality → qualityLevel | 取 QualitySettings.names；切档后重新检查相机、管线和允许选项 |
| P0 各向异性过滤 / 开关 | AnisotropicSetting → anisotropicFiltering | 修正旧脚本中对目标帧率下拉框的不相关联动，单独核对过滤状态 |
| P0 相机抗锯齿 / 下拉 | URPAntiAliasingDropdown → URPCameraOption、URPGameOptionsManagedCamera → legacyAntiAliasing | 关闭、FXAA、SMAA、TAA。核对实际关卡相机是否注册，避免误改预览相机、传送门视图 |
| P0 多重采样 / 下拉 | 现有 antiAliasing 与 forceAntiAliasing、forcedAntiAliasing | 关闭、2×、4×、8×。核对实际 URP Renderer 与目标采样数。与相机 AA 分列；不支持就禁用并说明 |
| P0 渲染比例 / 滑杆 | SpaceshipOptions.screenPercentage | 50%–100%。验证真实渲染目标尺寸与画面变化，避免与 URP 另一层缩放叠乘 |
| P0 升频方式 / 下拉 | DropDownUpscalingMethod → SpaceshipOptions.upsamplingMethod | 旧枚举有 Catmull-Rom、CAS、TAAU、EASU_FSR、DLSS。当前 Apply 中 UpdateUpscalingMethod 调用被注释。只列已接通并验证的方式，其余保留旧值，不宣传支持 |
| P1 高级图形 | 菜单新增可选项，复用当前 URP 和 Ridah 后处理链 | 阴影距离与质量、纹理质量、环境遮蔽、Bloom、景深、运动模糊、镜头特效。每项要能确认实际渲染路径且退出可恢复，不支持的效果不做假开关 |
| P2 设备扩展 | 显示器选择、亮度校准、菜单帧率限制、静态背景 | 仅在有实际使用需求和平台支持后开放 |

### 5.2 声音和字幕

| 选项 / 范围 | 复用 | 实施要求 |
| --- | --- | --- |
| P0 主音量 0–100% | GameVolumeSlider → GraphicOption.gameVolume ↔ masterVolume | 存 0–1。沿用全局 AudioListener.volume 时，普通音源不得再乘一次主音量。保留每个音源原始增益 |
| P0 背景音乐 0–100% | BGMVolumeSlider → bgmVolume ↔ musicVolume，BGMAudioOption | 旧脚本读取 bgmVolume，回调却写 gameVolume，必须修正。核对菜单与关卡 BGM |
| P0 效果音 0–100% | ShootVolumeSlider → shootVolume ↔ effectsVolume，ShootAudioOption | 同样修正写到 gameVolume 的旧回调。核对实际覆盖哪些效果源，未分类的音源不可笼统承诺受控 |
| P0 字幕开关 | SubtitleManager、showSubtitles | 开关即时预览；关闭时清理残留字幕。取消回到之前状态 |
| P1 界面音、环境音、对白音量 | 沿用 AudioManager、AudioCue、AudioOption，按需增加分组 | 分离前先明确哪些声音仍跟随效果音。禁止多分组重复衰减，新增偏好默认不改变旧混音 |
| P1 静音与试听 | 静音、取消静音恢复上一值、试听音乐与短音效 | 打开面板不自动播放多路音频；切页取消试听；设置页不重启关卡音乐 |

重点核对 GameAudioOptionAudio.cs 中的 GameOptionAudio 注册、AudioOption.Apply、框架 UI 音效及动态生成音源。用同一音源测主音量 100% / 50% / 0%，分类滑杆互不改值。主音量归零时任何关卡覆盖都不得恢复出声。

### 5.3 操作、HUD、语言和辅助

| 选项 | 复用入口 | 实施要求 |
| --- | --- | --- |
| P0 鼠标灵敏度 | SensitivityVariant → GraphicOption.sensitivity → PlayerAiming | 0.01–2.00，显示数值并支持恢复；确认实际视角响应 |
| P0 按键绑定 | RebindActionUI、ResetAllBindings、RebindSaveLoad、现有 RebindActions | 读取当前动作与绑定，按动作分组，显示冲突、重新捕获、取消、恢复单项和全部。重绑在副本上完成，应用后同步 PlayerInput 与旧 rebinds 键；旧 OnDisable 不能把取消的草稿写入 |
| P0 旧键盘方案 | DropDownFPSKeyboardScheme → SpaceshipOptions.fpsKeyboardScheme | WASD、IJKL、ZQSD。先确认当前 PlayerInput 实际读取路径，不生效则放兼容说明或禁用 |
| P0 旧跳跃选项 | AutoBhop、MiddleWheelJump → GraphicOption 的同名偏好 | 保留既有值，不越过 GOKZ 模式规则。没有当前消费者时标明不可用，不在 UI 任务里修改运动逻辑 |
| P0 速度与字号 | DropDisplaySpeed.cs 中的 ToggleSpeedDisplay、SpeedFontSize | 旧 displaySpeed、showSpeed、GokzProfile 对应关系要实测。字号旧范围 0.1–1，只标注真正受控的文字 |
| P0 计时、移动数据、提示 | showTimer、showMovementData、showTips → ApplyPlayerHud / ApplySessionHud | 每项列出控制的实际 HUD 元素，核对关卡强制状态。不要新增第二个计时器或速度显示 |
| P0 语言 | english，中文 / English | 同步标题、选项名、下拉选项、错误、记录、技术说明、图鉴和键位提示。配置缺译时回退；图鉴搜索不随当前语言丢掉另一种语言 |
| P0 辅助 | reduceMotion、highContrast | 减少背景运动、翻页旋转和缩放；提高文字对比度，锁定、完成状态同时用图形和文字表达 |
| P1 界面与字幕 | UI 比例、字幕字号和底色、提示时长、准星显示 | 只绑定已有或新增的明确目标；考虑宽屏、长文本与暂停菜单。保留原准星和 HUD 所属关系 |
| P2 视角与设备 | 反转 Y、FOV、手柄灵敏度和死区 | 另核对相机、传送门、视图模型和输入消费者，不在本期重写视角 |

校验同一个控件没有 OnEnable、Inspector 和代码三份回调。旧脚本文件名与类名不一致时先验证 Unity 是否能挂载，保留 .meta 与既有序列化引用；必要时另加可挂载的薄适配器。

### 5.4 偏好与存档管理

- P0 自动保存、继续游戏、查看最近有效关卡、恢复本页默认、恢复全部设置、恢复按键。重置设置与删除进度分别确认，说明影响范围。
- P0 保留 LUO.GameFramework.Settings.v3、GraphicOption / SpaceshipOptions / URPCameraOption 的旧偏好、rebinds，以及 Application.persistentDataPath/LUO/Progress.json。不要把玩家存档写进 Assets。设置应用统一经 LuoSettingsService，进度经 LuoProgressStore。
- P0 删除进度必须二次确认，列明将丢失的进度、检查点、收藏或记录，默认焦点为取消。禁止使用 PlayerPrefs.DeleteAll，不连带删除其他 GOKZ 档案或键位。测试时只操作隔离副本。
- P1 备份与恢复、损坏文件保留、旧档迁移日志。出现旧设置与框架偏好冲突时先记录读取优先级，单次导入并验证，不让启动过程反复覆盖新偏好。

## 6　渲染图鉴

**P0 现有功能**：沿用 RenderAtlas、RenderAtlasResults 的查询行为。全部、最近、收藏、未完成四个筛选；编号、中文、英文、别名和缩写搜索。选中关联关卡时一次设置分类、章节和关卡 ID。退出详情回到原筛选、搜索词和滚动位置。

**P1 独立技术词条**：当前图鉴从 FlattenLevels 取数据，没有关卡的技术无法单独登记。新增可选 AtlasEntry 资源，与关卡多对多关联，先录少量真实例子验证。现有关卡没有词条时继续显示原 technicalNotes，不丢已有内容。

| 作者字段 | 内容 |
| --- | --- |
| 身份 | entryId、原技术索引编号、所属分类、排序、中英文名、缩写、搜索别名 |
| 展示 | 一句话说明、原理正文、关键参数和单位、对照图片或短演示、参考资料、相关术语 |
| 关联 | relatedLevelIds、relatedEntryIds、可见状态、可选解锁条件。支持零关、一关、多关；一关可以关联多个词条 |
| 玩家状态 | 已读、词条收藏、最近查看按 entryId 单独存储。关卡收藏仍按 levelId。阅读不能计作通关 |

**界面**：技术分类与搜索 → 词条列表 → 详情 → 关联关卡。没有地图也能阅读，显示“暂无关联关卡”；未解锁的关卡说明原因。预览按需加载，缺图仍可阅读。用[技术总索引](../../../../Docs/RENDER_TOPICS.md)核对编号，切勿把 1030 项自动变成可玩关卡。

## 7　记录、收藏与结算

| 页面 | 显示和计算 |
| --- | --- |
| P0 最近游玩 | 按 lastPlayedUtcTicks 倒序，保留原 Recent 列表。当前上限 50 条，页面要明确“最近”范围 |
| P0 全部记录 | 从完整进度读取关卡记录，不能只查 Recent。按目录 levelId 区分关卡和分类/章节完成标记。支持分类、章节、已完成、进行中筛选，时间按原精度保存，展示时格式化 |
| P0 关卡详情 | 名称、编号、所属章节、完成状态、最近日期、最近用时 lastTimeSeconds、最佳 bestTimeSeconds、尝试 attempts、检查点读取 checkpointUses、收藏、返回关卡。无成绩用“—”，不显示为零秒 |
| P0 总览 | 已完成 / 可计完成关卡、分类和章节进度、最近一次、收藏数。排除开发中、未发布、不可保存完成的条目；锁定但已发布的可计关卡保留在分母。空分母显示“—” |
| P0 结算 | 关卡名、本次时间、原最佳、新纪录、尝试和检查点使用情况、记录是否保存。标明本次与累计，旧档只有累计时不冒充本次。重试、图鉴、返回选关、下一关统一走现有服务 |
| P1 历史统计 | 如需每局历史、首通日期、累计游玩时长、按模式成绩、历史趋势，另增记录结构。旧汇总值无法反推出逐局明细，缺失项显示未知 |

浏览、搜索、收藏不计尝试。成功进入才计开始，同一结束事件只记一次。关闭成绩记录不覆盖旧最佳。已移除关卡的历史保留并标记不可用；同 ID 改名重排后仍能找到原记录。框架成绩与 GOKZ 专有记录、回放分开，避免不同规则混榜。

## 8　实施与验收顺序

各行第一格表示已接线，第二格表示已实测。用临时副本验证，未运行不要勾第二格。沿用仓库对 Unity 操作和提交的约定。

| 任务 | 接线 | 实测 | 交付和通过条件 |
| --- | --- | --- | --- |
| S01 原脚本盘点 | [ ] | [ ] | 对照原 Main、LevelScroll、Options 与当前 Prefab；逐控件记录路径、旧组件、当前组件、回调、实际读取者。区分直接挂载、通过适配器复用、无法复用的具体原因 |
| S02 验证旧脚本可用 | [ ] | [ ] | 先接 BGM、相机 AA、灵敏度三个代表控件。验证不重复监听、打开不写值、取消不落盘、应用一次、重启保留；核对背景音乐与主音量独立 |
| S03 主页与导航 | [ ] | [ ] | 旧式入口与状态切换，七个按钮可达，统一返回与焦点。主菜单、暂停、弹窗不会双重响应 |
| S04 选关与进入 | [ ] | [ ] | 同章 A/B、单关 C、未发布占位、前置锁定、缺图与长名称。直接开始和配置后开始行为一致，不改四个原 ID 与地图 |
| S05 全局渲染与临时覆盖 | [ ] | [ ] | 依 5.1 核查每个实际消费者。测试菜单 → A 强制覆盖 → 暂停改偏好 → B → 返回，另测加载失败回退。全局设置不被关卡写坏 |
| S06 声音、输入、HUD、语言 | [ ] | [ ] | 对照 5.2–5.3 完成原脚本接线。验证重绑取消、字幕、双语、音量分组、兼容项与未接入提示 |
| S07 图鉴 | [ ] | [ ] | 现有四种筛选与搜索可用，跳转并返回保留位置。P1 测零关、多关词条，关卡收藏和词条收藏独立 |
| S08 记录和进度 | [ ] | [ ] | 隔离数据造 51 条以上记录，验证最近与全部差异、重排不丢、完成不重复、无成绩与失效关卡显示正确 |
| S09 存档与整体验收 | [ ] | [ ] | 冷启动、继续、设置应用和取消、异常恢复、隔离测试档重置。检查中文字体、窗口和全屏、1280×720 / 1920×1080 / 超宽屏，连续进出三轮，无重复订阅或遗留音频 |
| S10 文档与资源核对 | [ ] | [ ] | 对比原关卡、场景、目录 ID、旧脚本 GUID 与存档兼容；查新增资源及 .meta，更新 Docs/UI_AND_SETTINGS.md、Docs/PROJECT_MAP.md 和交接表 |

P0 完成后再做 P1，P2 单独排期。每个任务写明旧版脚本真实参与的代码位置、Inspector 对象路径、运行结果与未接入项。截图只能证明外观，设置还需附实际生效值、取消和重启复测结果。

## 9　交接记录

| 日期 / 任务 | 改动和复用的旧脚本 | 验证 / 遗留 |
| --- | --- | --- |
| 2026-12-15 / 规划 | 仅本方案和文档导航 | 依据本地静态代码与资源；未实施或运行。先做 S01，再做 S02 |
| 2026-12-15 / 菜单整合续作 | `LuoMenuPrefabView`、`LuoLegacySettingsPanel`、`LuoLegacyUtilityPanel` 将旧式视觉控件接到 GameFramework 服务；新资产位于 `Assets/Ridah/GameFramework/` | Unity `6000.6.8f1` CLI 编译通过；主页、选关、设置、图鉴/记录、A/B/C、暂停、结算、返回已有限运行验证。宽屏、全量旧字段、输入/语言矩阵、冷启动、构建和干净检出仍待验证。完整状态见 `MENU_INTEGRATION_CHECKLIST.md` |
