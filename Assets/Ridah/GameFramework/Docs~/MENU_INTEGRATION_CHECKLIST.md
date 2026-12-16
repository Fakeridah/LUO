# LUO 旧菜单外观与现有关卡整合清单

> 新一轮菜单改造按 [菜单视觉定稿与 Unity 实施清单](MENU_UI_HANDOFF.md) 执行。下文记录旧版实施和回归，旧版外观要求已由两张定稿取代。

2026-12-16 · 接续 F01–F14 · M01–M07 已实施并有限运行；M08 的菜单依赖闭包、背景贴图核对和 Windows Player 构建已完成，完整回归仍部分待验。下方复选项是完整验收标准；未满足的宽屏、语言/输入矩阵和干净检出仍保留未勾状态。

## 当前执行状态

| 任务 | 实施状态 | 已核实范围 / 尚未完成 |
| --- | --- | --- |
| M01 基线 | 基线已记录 | 目录、场景、设置和工作区边界有记录；缺少旧菜单运行态同机位截图 |
| M02 文字 | 根因已修，部分运行确认 | 旧 `Arial.ttf` 路径使 `LuoGameUI.Awake()` 中断；替换为 `LegacyRuntime.ttf`，TMP 加 SIMKAI CJK 回退。中文在新菜单可见；设置页中英切换已验证，尚未完成全页面语言、构建字体矩阵 |
| M03 旧视觉样板 | 已实施 | 旧 MainMenu 3D 背景、主页层级、横向卡片和 Options 分页移植为可编辑 Prefab；仍缺旧版/新版同机位对照和长文本全尺寸验收 |
| M04 框架接入 | 已实施并运行 | 仍由 `LuoGameUI`/`LuoGameServices` 驱动页面栈和业务；独立 Prefab 根不在 `Render()` 清理区。Main、选关、设置入口及回退流程已运行 |
| M05 目录与卡片 | 已实施并运行 | 分类、章节和 A/B/C 按稳定 ID 绑定；卡片横向切换；未发布项保留且不能开始。空目录、热键/手柄和大量条目边界未测 |
| M06 加载与返回 | 已实施并运行 | A/B/C 进入、暂停/恢复、C 结算、返回选关已走现有服务。加载失败、锁定绕过、冷启动继续和检查点恢复仍未完整回归 |
| M07 设置/图鉴/记录 | 已实施并有限运行 | 使用旧 Options 的分组和下拉控件；主页/暂停设置入口、草稿取消；图鉴搜索/筛选、记录和收藏页接入。英文开关切换后全屏、质量、抗锯齿、帧率下拉选项已实测即时本地化；所有旧字段实际消费者、完整语言矩阵与重绑定流程未验完 |
| M08 依赖与回归 | 部分完成 | MainMenu、MenuBackground、菜单 Shell 和 5 个页面 Prefab 的递归依赖都位于 `Assets/Ridah/`；旧背景的本地贴图覆盖已在 MainMenu Play Mode 实测。StandaloneWindows64 Player 构建成功，BuildReport 0 错误、886 条项目/依赖警告。仍未做干净检出、2560×1080 和完整输入/语言矩阵；最后一次 Editor Console ground truth 采样（05:13 CST）为 0 错误、235 条警告 |

运行证据（本机 `Temp/UIReview/`，被 Git 忽略，不随仓库分发）：主页最终背景 `MenuFinal1280.png`，选关 `ChaptersAfterFix1920.png`，设置 `LegacySettingsFinal1280.png` / `LegacySettingsRestore1920.png`，中英设置 `LegacySettingsChineseVerified1280.png` / `LegacySettingsEnglishVerified1280.png`，图鉴 `LegacyAtlas1920.png`，记录 `LegacyRecords1920.png`，A/B/C `TestA.png`、`TestB.png`、`TestC.png`，结算/返回 `TestCResults.png`、`ReturnFromResults.png`。验证分辨率为 1280×720 与 1920×1080；没有 2560×1080 的证据。

2026-12-16 Unity CLI 最终状态：`compilationFailed=false`、`compiling=false`；Play Mode 已停止，活动 MainMenu 场景 `isDirty=false`。Editor Console ground truth 最后一次采样（05:13 CST）为 0 错误、235 条警告。StandaloneWindows64 Player 构建成功，BuildReport 为 0 错误、886 条警告。中英切换和下拉选择/取消测试没有应用设置草稿，`Progress.json` SHA256 与测试前一致。Console 未清理；完整回归仍有 2560×1080、输入/语言矩阵和干净检出待验。

## 给接手对话

> 阅读 AGENTS.md、Assets/Ridah/GameFramework/Docs~/MENU_INTEGRATION_CHECKLIST.md 和 Docs/UI_AND_SETTINGS.md。先读取“当前执行状态”，只继续未完成的 M08 验收缺口；不要重做 M01–M07 或 F01–F14。保留旧 MainMenu 的场景构图、主菜单、横向选关与 Options 控件，以及 GameFramework 当前目录、设置、图鉴、记录、加载和存档。保护旧场景、关卡场景、目录数据与存档格式；每次交接写明完成项、文件和运行证据。

首选方案是沿用现有 Bootstrap 和 MainMenu 入口，**在当前菜单场景中使用独立的旧风格视图副本**。优先保留用户认可的功能。旧单张关卡卡片继续作为操作单位，多关章节有明确的章节归属。后续如要让旧地图也进入目录，见文末独立任务 X01。

## 1. 保留范围与静态核对

| 对象 | 本机核对结果 | 实施边界 |
| --- | --- | --- |
| 启动与切换 | 构建入口为 GameFramework/Scenes/Bootstrap.unity，菜单是同目录的 MainMenu.unity。LuoMainMenuRuntime.Start 会获取服务、设置目录，非加载时显示主页 | 保留当前场景路径、GUID、入口组件和加载流程。不要把两个同名 MainMenu 场景同时加载 |
| 内容 | [LuoGameCatalog.asset](../Resources/LuoGameCatalog.asset) 有 2 个分类、2 个章节、3 个可玩测试关、1 个未发布占位 | 保留四层数据、原有排序、状态、场景与 ID。目录完整性按实际资源评估，不能以旧菜单按钮数或知识索引行数代替 |
| 现有 UI | [LuoGameUI.cs](../LuoGameUI.cs) 同时负责页面栈、数据绑定、输入和运行时控件。Render 会销毁 body 的子对象并重建页面；BuildCanvas 创建排序 100 的 Overlay、不透明背景和近乎不透明的窗口 | 保留导航和业务。独立挂载可编辑视图，控制遮挡。不要把固定 Prefab 放进每次刷新的销毁区 |
| 加载与进度 | [LuoGameServices.cs](../LuoGameServices.cs) 创建常驻 UI 并管理场景切换、输入与存档。旧按钮发送 StartLevelN，收发闭环尚未验证 | StartLevel、ContinueGame 等现有服务是唯一执行入口。旧 GPI 页面状态、启动消息、旧完成图标和管理器不再驱动新视图。底层现有 GPI 加载器保留 |
| 文字 | 主界面使用 TMP，CreateFrameworkFont 组合默认字体与 Resources/LuoCjkFont；加载状态与百分比另用 LegacyRuntime.ttf。旧主按钮、卡片、返回键也有不同字体链 | 用户报告缺字或无字，尚未复现原因。分别检查文本值、可见性、布局和字形。不能仅凭中文字体文件存在判定修好 |
| 资源生成 | Tools/BuildLuoFrameworkAssets.cs 的创建流程会建立菜单场景、测试场景并重新填充目录 | 不运行重建流程覆盖手工成果。若需新的只读审计工具，放入 Ridah 的 Editor 目录。区分历史生成脚本与日常编辑入口 |

### 回归用的四个条目

| 分类 / 章节 | 原关卡 ID | 原场景 | 界面验收 |
| --- | --- | --- | --- |
| 05 / 05.01 起点与恢复 | test.coordinate.start | Test_A.unity | 同章第一张卡，起点与方向 |
| 05 / 05.01 起点与恢复 | test.coordinate.checkpoint | Test_B.unity | 同章第二张卡，检查点恢复 |
| 采样分类 / 流程章节 | test.progress.finish | Test_C.unity | 单关章节可直接显示详情和开始按钮 |
| 采样分类 / 占位章节 | render.sampling.visualization-placeholder | 空 | 保留未发布状态，说明原因，任何入口均不可启动 |

以目录实际名称和编号绑定，表中描述不写死到 UI。若接手时目录已有增量，先更新基线，完整保留增量。

## 2. 资源落点与旧资源取舍

新增菜单资源以 Assets/Ridah/GameFramework/ 为根。现有 RidahUI、RidahAudio 等已在 Ridah 下的公共资源按原 GUID 复用。框架现有脚本留在原处。下表为拟建位置，按需创建。

| 相对路径 | 内容 |
| --- | --- |
| Scenes/MainMenu.unity | 现有菜单场景，挂入背景与菜单视图。保留入口和原 .meta |
| UI/Menu/Prefabs/ | MenuShell、HomeView、ChapterBrowser、LevelCard、LevelDetail、设置和图鉴等页面 |
| UI/Menu/Art/ | 选用的背景模型、材质、纹理、VFX、Volume、图标与预览备用图 |
| UI/Menu/Styles/ | 字体组合、TMP 样式、颜色、尺寸、选中态和动效参数 |
| UI/Menu/Scripts/ | 页面绑定、卡片数据、吸附滑动、焦点与预览绑定 |
| UI/Menu/Editor/ | 可选的只读依赖、文本和目录校验 |
| Docs~/ | 本清单与以后需要的核对记录 |

### 旧资源核对表

只读原件。以下为对旧场景及五个 Prefab 的直接 GUID 扫描，仍需递归查材质贴图、嵌套 Prefab、脚本与动态加载路径。

| 来源（相对 Assets/） | 取用 | 副本中解除或替换 |
| --- | --- | --- |
| Scenes/MainMenu/MainMenu.unity | MainHouse、ViewCamera、MainView、灯光、Background、Galaxy、MainCloud、BiggerCloud、CyberLine 等构图参考 | 不带旧 EventSystem、OnMainMenuStart、LoadGame、LoadTutorial、存档对象、编辑器视点和无关测试物体 |
| Scenes/MainMenu.prefab、Scenes/Main.prefab | 标题、主按钮、留白、层级、选中反馈、转场节奏 | 拆除副本里的 StateMachine、SetStateAction、旧消息、自动播放音源和固定跳转；保留视觉所需的动画引用 |
| Scenes/LevelScroll.prefab | 横向滑动、中心吸附、Previous / Next、缩放、旋转、淡入反馈 | 移除示例图、示例面板、固定索引。原配置开启无限循环，首版默认同章有边界，只有一张卡时不生成重复卡 |
| Scenes/Level1.prefab | 封面比例、标题排版、通关标记位置 | 清除 StartLevel1、ToggleGameObjectAction、旧 UnityEvent 和实例覆盖。卡片绑定真实目录，禁止把默认图和文字当作每关内容 |
| Scenes/Options.prefab、Scenes/KeyboardRebind.prefab | 参考控件外观、返回键、分组和间距 | 旧选项字段与 PlayerPrefs 值都要并入新版设置草稿、应用、取消和恢复默认流程。新版页面重画控件并通过适配层读写旧值，不把旧的即时写入组件直接挂到新 Prefab。记录每个旧字段是否仍影响当前运行路径，失效项保留为兼容信息并明确标示，不能伪装生效 |
| Models/MainMenu、Materials/MainMenu、VFX/Effects/Cloud、Scenes/MainMenu 下的 Volume 与光照 | 挑选背景确实用到的依赖，复制并重绑或复用 Ridah 已有资产 | 原场景 LightingData 不直接套到新场景。核对渲染层、后处理、材质、曝光和烘焙引用 |
| Plugins/Simple Scroll-Snap | 旧横滑使用 SimpleScrollSnap 和 Fade、RotateY、Scale | 原目录受 Git 忽略。优先用 Ridah 内的 uGUI ScrollRect + 吸附组件复现所需行为，避免复制重复程序集与插件示例 |
| Levels/Level.asset、Resources/GameSaveManager.prefab、Resources/RebindManager.prefab | 只用于核对旧链路 | 不复制旧进度和重绑定管理器，不新建同名 Resources 键，不从旧按钮写入第二份进度 |

**迁移规则**：通过 Unity 资产操作建立副本，保留源 GUID，副本分配新 GUID。若复制后仍是指向旧目录的 Variant 或嵌套实例，逐层重绑。不要整目录搬运 Assets/Scenes，不直接复制旧 .meta，不修改项目忽略规则。检查新菜单引入的自有资源均落在 Assets/Ridah/，既有引擎包与公共框架依赖列为例外并逐条记录。副本不得隐式引用旧目录，即使本机看上去正常。

## 3. 玩家看到的结构

**主页**沿用旧场景的空间背景与标题排布，前景保留继续游戏、章节选择、渲染图鉴、游戏记录、游戏设置、关于和退出。主操作集中成组，次要入口弱化，避免整屏实色面板遮住背景。无存档时突出章节选择。去掉面向开发者的测试流程、稳定 ID、内部路径提示，真实错误仍可在诊断信息中查到。

**选关**保留旧卡片横向浏览，把三个层级分到不同位置，避免章节标题与可玩按钮混排。

~~~text
返回       坐标空间与变换  /  05.01 起点与恢复         章节进度

分类侧栏      当前分类下的章节切换栏
            ┌──────────────────────────┐
            │        当前关卡封面        │   关卡名称、状态
  05        │       05.01a             │   简介、最佳时间
  …       ‹ │       起点与方向          │ ›  前置条件、收藏
            └──────────────────────────┘
                1 / 2   ● ○                 进入设置    开始
~~~

- 只有一个子关时直接呈现完整卡片，无需再点一次章节。多关时只展示当前章节的卡片，前后箭头只选卡。跨章交给章节栏或结算的下一关。点击封面只选择，明确点击开始才进入。
- 标题有分类、章节、关卡三种层级。默认只强调当前关卡。封面缺失时使用独立的图形底纹、编号和名称，不重复挂旧 Level1 图片。锁定、未发布、已完成和收藏均有文字或图标支持。
- 游戏设置、渲染图鉴和记录保留原有信息量、筛选和操作。使用同一标题、返回控件、字体和焦点样式。长列表允许滚动，图鉴不强行套成单张横向卡片。

## 4. 分步任务与交付标准

第一格为实施，第二格为验证。场景运行与截图按当前任务授权和 AGENTS.md 进行。没有实际画面证据时不勾视觉验收。

### M01　冻结基线与建立对照

- [ ] 核对工作区未提交文件，记录当前 Bootstrap、菜单、目录、玩家、测试图、旧菜单和已有存档的状态。以只读方式记录全部 category / chapter / level ID、排序、父子关系、发布状态和场景路径。记录设置分组、图鉴过滤器和各页面操作。保留旧菜单主界面、横滑卡片和当前文字异常的截图或明确缺少哪项证据。
- [ ] 验收：交接表能指出每份截图来自哪套场景、分辨率、语言、入口，以及比较范围。不得清档、重建测试图或覆盖其他对话改动。

### M02　定位无字、缺字与遮挡（依赖 M01）

- [ ] 在主页、卡片、设置、图鉴搜索框、输入占位、通知和加载页各抽样。先区分字段为空、文字全不可见、只有中文缺失、只有动态控件缺失。检查 text 值、语言字段、父级启用、RectTransform 尺寸、LayoutGroup、Mask、CanvasGroup.alpha、淡入中断、材质与 Canvas 顺序，再查 TMP 默认字体、LuoCjkFont、SIMKAI.TTF、图集、回退链和加载页 Legacy Text。新视图统一文字组件样式，保留现有加载回调兼容性。
- [ ] 验收：中英文切换后标题、正文、数字、标点、按钮、禁用原因和搜索输入可见。检查首次显示、快速切页、返回、重启和构建版本。记录复现条件、真正原因、修复前后截图，不把猜测填为根因。

### M03　提取旧视觉并制作样板（依赖 M01，文字采用 M02 方案）

- [ ] 先做一个能在 Inspector 独立编辑的主页和一个可配置的关卡卡片。参考旧场景相机、灯光、标题和横向卡片，保留主体构图。将背景、内容、标题、按钮、卡片、状态徽标和焦点反馈拆成可复用 Prefab。场景预览可以使用占位数据，运行时全部替换。
- [ ] 验收：同机位对照旧版和样板，能辨认原背景、按钮布局及卡片比例。无需 Play Mode 即可调整字体、留白、封面、颜色和动效参数。检查长中文名、英文名、无图和已完成卡片。记录样板截图后再铺开其他页。

### M04　接入当前入口和页面栈（依赖 M02、M03）

- [ ] 由当前 MainMenu 场景注册 MenuShell 到常驻 LuoGameUI，场景卸载时注销。兼容服务切换中和编辑器直接打开菜单两种时序。保留 ShowMainMenu、ShowChapterBrowser、Refresh、返回栈和输入上下文。分离视图挂载点与会被 Render 清空的 body。替换页面时仅刷新内容，绑定和解绑监听成对。先给主页、选关接替换入口，未迁移页仍由原页面绘制。
- [ ] 验收：同一时刻只有一个可交互的页面、一个有效 EventSystem 和 AudioListener。主页不被 FrameworkBackdrop、BackdropTint、windowFrame 或旧淡入遮住。加载、错误、通知、字幕层仍在正确层级。空引用或视图缺失能退回框架页面，不黑屏、不重复响应。

### M05　按目录生成章节和横向卡片（依赖 M04）

- [ ] 按 sortOrder 从 Catalog 读取分类、章节、关卡。绑定 selectedCategoryId、selectedChapterId、selectedLevelId，使用稳定 ID 恢复选择。切分类校验章节，切章节重新建立当前卡组。保留返回位置、焦点和上次选中项。用实际卡片数量计算吸附位置和翻页范围，手柄或键盘与鼠标拖拽保持同步。动画使用不受暂停影响的时间。
- [ ] 验收：A、B 在同章可来回切换，C 单关不重复，未发布占位不误启动。空分类、空章节、禁用项、缺图、长标题和快速连续切换都能恢复。检验新增或调整顺序后无需改 Prefab。测试数据使用临时副本，不写回正式目录。

### M06　详情、开始与关卡返回（依赖 M05）

- [ ] 复用现有详情字段、收藏、进入设置与 LuoLevelSessionOptions。开始调用 LuoGameServices.StartLevel，继续调用 ContinueGame。权限与可用原因使用现有目录和服务，核对父分类、章节、关卡状态是否一致。不要用按钮序号、StartLevelN 或 SceneManager 直接跳转。结算的下一关继续走 GoToNextLevel。回到选关时按刚才的 ID 定位。
- [ ] 验收：锁定项可看原因，不能通过图鉴、记录、继续或连点绕过。加载失败可返回原选择。A → B → C、暂停重试、返回选关、回主页和继续游戏不丢原记录。若发现现有服务规则缺口，单独记录复现与建议，避免借换肤改通关规则。

### M07　设置、图鉴、记录和附属页面换肤（依赖 M04、M05）

- [ ] 复用 Settings 各分组的草稿、应用、取消、恢复、重绑定和存档管理，并合入旧 Options 的有效字段：分辨率、刷新率、全屏、VSync、质量、帧率上限、各向异性过滤、URP 抗锯齿、升频方式与渲染比例、灵敏度、WASD/IJKL/ZQSD 方案、自动连跳、滚轮跳跃、速度显示与字号，以及主音量、BGM 和射击音量。保留旧 `GraphicOption`、`SpaceshipOptions`、`URPCameraOption`、音量组和 GOKZ 设置的 PlayerPrefs 兼容键，单一 Apply 时正确回写；取消不写。旧 BGM/射击音量控件存在写入主音量键的错误，新适配必须按各自字段正确保存。当前运动或相机路径不读取的旧字段只作为兼容偏好显示，并说明不影响当前游戏。保留图鉴全部、最近、收藏、未完成及搜索、滚动、跳转。记录页保留成绩与尝试数据。进入设置、关于、技术信息、确认弹窗、错误、通知、暂停与结算采用同一套基础控件。先换视觉，避免重写查询、存档和 GOKZ 逻辑。
- [ ] 验收：设置从主页和暂停都能打开，返回各自来源。新版字段与旧 PlayerPrefs 互相读写一致。应用会生效，取消不会留下即时修改，恢复默认覆盖两套仍在使用的字段。搜索或重绑时不触发返回或角色动作。图鉴与记录跳转要同时定位分类、章节和关卡。更改语言、过滤、收藏后不丢焦点和选中项。常驻暂停页在菜单场景卸载后仍可使用，不引用已销毁的菜单对象。

### M08　检查依赖与非破坏性回归（依赖 M06、M07）

- [ ] 递归核对新菜单场景、Prefab、材质、字体、脚本、动画和运行时路径。列出新增依赖及来源，清除副本中旧消息、旧 UI 监听、插件示例与失效引用。用 Git 文件清单检查每个新资源及 .meta 均可随项目带走。对比 M01 基线，确认原场景、旧菜单、当前关卡、目录数据、玩家、外部包及构建入口未被意外改写。
- [ ] 验收：按下表提交记录。交付前确认可通过切回原框架视图回退，无需回滚关卡或玩家存档。更新 Docs/UI_AND_SETTINGS.md 和 Docs/PROJECT_MAP.md 中实际改变的入口与路径。

## 5. 最终检查表

| 范围 | 通过标准 | 证据 |
| --- | --- | --- |
| 外观 | 旧式主菜单、选关、设置、图鉴和记录已在 1280×720 / 1920×1080 运行检查；缺少旧版同机位对照及 2560×1080 | 部分通过 |
| 文字 | 中文主菜单和设置文字可见；中英切换、长名称、中文输入、加载文本全矩阵未验 | 部分通过 |
| 导航 | 鼠标路径的分类/章节/卡片、设置、图鉴/记录及 A/B/C 返回路径已运行；键盘/手柄、快速反复三轮未验 | 部分通过 |
| 内容 | 目录保持 2 分类、2 章节、3 个可玩关和 1 个未发布占位；占位不能开始，A/B/C 场景流程已测 | 部分通过 |
| 游玩 | A/B/C 加载、暂停/恢复、C 结算和返回选关已测；Bootstrap 冷启动、重试与检查点恢复完整链未验 | 部分通过 |
| 存档 | 运行测试期间 Progress.json 哈希未变；设置草稿取消已测。隔离数据重启、旧记录迁移和重绑定矩阵未验 | 部分通过 |
| 依赖 | 8 个菜单场景/Prefab 入口递归依赖均在 Assets/Ridah；StandaloneWindows64 Player 构建 0 错误 | 部分通过（干净检出未执行） |

## X01　可选的旧地图接入，单独排期

这次按“保留现有关卡内容，复用旧界面”执行。旧目录 Level1–Level10 只说明曾有按钮。磁盘上还存在 FirstRoom、多个 Level 场景、两个不同位置的 Level_2.unity 和第三方示例。不能按名称直接推断哪张是正式地图。

- [ ] 如另行接入，逐项建立“旧卡片和消息 → 接收者 → 场景完整路径与 GUID → 启动依赖 → 原完成条件 → 拟归属章节和新 ID”映射。无证据条目标为待确认。先检查旧地图是否依赖 Boot、GameLevel 或多场景组合。
- [ ] 使用独立场景副本或包装场景做单图验证。检查玩家、相机、事件、保存键、完成信号和退出清理。在单独的目录副本验证通过后，再考虑合入现有目录。保留旧文件、原进度和原 A/B/C，不批量迁移示例。

## 交接记录

| 日期 / 任务 | 文件与实际完成内容 | 证据及剩余问题 |
| --- | --- | --- |
| 2026-12-15 / 规划 | 本清单，Docs 导航 | 静态核对附件、序列化与代码。未运行、未迁移。下一步 M01 |
| 2026-12-16 / M08 背景依赖与 Player 构建 | `MenuBackground.unity`、`LuoMenuLocalLightmapOverride.cs`、本地旧光照贴图、9 个体积组件的编辑器引用隔离、CubemapFog/kMotion shader 兼容；对应 `Docs/` 记录 | Unity CLI 重编译成功；MainMenu Play Mode 截图 `Temp/UIReview/MenuFinal1280.png` 可见旧彩色玻璃与中文菜单；8 个菜单根依赖闭包无 `Assets/Ridah/` 外项目资源。StandaloneWindows64 Player 构建成功，0 错误、886 条警告。剩余干净检出、2560×1080、语言/输入完整矩阵 |
| 2026-12-16 / 设置页双语下拉修复与验证 | `LuoLegacySettingsPanel.cs`、`Docs/UI_AND_SETTINGS.md`、本清单；选项根据设置草稿语言刷新，项目质量档本地化，英文长标签缩短 | Unity Play Mode 中中/英文选项及即时切换已确认；通过 EventSystem 指针事件打开全屏下拉、选中“最大化窗口”，再取消并确认草稿恢复、PlayerPrefs 不变。进度存档 SHA256 未变。截图 `LegacyDropdownOpenPlay.png`、`LegacySettingsChineseVerified1280.png` / `LegacySettingsEnglishVerified1280.png`。构建 0 错误、886 条警告；最后一次 Console ground truth 采样（05:13 CST）为 0 错误、235 条警告。完整宽屏、语言/输入矩阵与干净检出仍待验 |
