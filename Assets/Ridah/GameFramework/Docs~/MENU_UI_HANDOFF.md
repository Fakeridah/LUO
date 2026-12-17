# LUO 菜单视觉定稿与 Unity 实施清单

2026-12-16 · **菜单已接入，视觉与完整回归仍有待验项**。下面的尺寸是按原图估读的对齐目标，颜色、动效、适配与未出图页面的布局是实施建议。本轮证据与限制见文末。

## 0　复制给实施 AI

> 请执行 Assets/Ridah/GameFramework/Docs~/MENU_UI_HANDOFF.md 的 U00–U09。先打开文内两张原图，核对现有运行入口、引用和未提交改动。直接改造已有的 LUO 菜单，保留老脚本、目录、文章、记录、存档和场景流转。首页只按 A，所有二级页面与弹层只按 B。先接通真实首页、图形页、选章页并截图校对，再用同一组组件覆盖其余页面。不能交付截图热区、另一个演示场景或只有设置页换肤的半成品。所有新增 Unity 资源、脚本归 Assets/Ridah/。逐项执行并回填文末证据，缺素材、缺实际效果或没有跑过的检查保持未完成。遵守仓库 AGENTS.md，保护本地工作、原始场景和用户数据。

**优先级**　本页和下面两张图决定视觉。现有工程决定数据、可用操作和兼容性。[旧功能清单](MAINMENU_SPEC.md) 补充业务边界，[旧整合清单](MENU_INTEGRATION_CHECKLIST.md) 供查历史接线和回归。旧文中关于照搬原 Options 排版、旧首页背景和全屏横向卡片的要求由本页覆盖。保留功能时不要把过去列过的扩展设想当成已实现项。先读 [UI 与设置](../../../../Docs/UI_AND_SETTINGS.md)。

### A　首页唯一参考 · 1670 × 941

![定稿 A，首页章节选择高亮](Concepts/LUO-MainMenu-PixelFocus.png)

### B　所有内页唯一参考 · 1672 × 941

![定稿 B，游戏设置图形标签，抗锯齿行选中](Concepts/LUO-Approved-Secondary.png)

请在磁盘打开以上原图看字形和间距。不要使用同目录的 Minimal 或 Settings-PixelFocus 变体。定稿 A 是首页焦点示例，B 是设置的一个状态。图中的示例值不写入玩家偏好，图中的“章节选择”和“光栅化”也没有数据绑定关系。

## 1　先定位真正运行的 UI

下文相对路径以 `Assets/Ridah/GameFramework/` 为根。按“资源加载 → 实例 → 可见控件 → 点击回调 → 数据消费者”逐条确认。

| 定位 | 本次静态核对 | 实施要求 |
| --- | --- | --- |
| [LuoGameServices.cs](../LuoGameServices.cs)、[LuoMainMenuRuntime.cs](../LuoMainMenuRuntime.cs) | 常驻服务与菜单入口，服务含 EventSystem 创建路径 | 沿用现有启动、场景切换、暂停与输入所有权。不要新增第二个启动器、EventSystem 或保存管理器 |
| [LuoGameUI.cs](../LuoGameUI.cs) | 加载 `Resources.Load<LuoMenuPrefabView>("Menu/LuoMenuShell")`。`Render()` 清空动态 body，控制页面、窗口和输入，另有旧 Canvas 禁用逻辑 | **先打开 [运行外壳](../Resources/Menu/LuoMenuShell.prefab)**。固定 UI 不能放到每次 Render 都销毁的 body。保留页面栈、确认回调、草稿、加载和报错 |
| [LuoMenuPrefabView.cs](../UI/Menu/Scripts/LuoMenuPrefabView.cs) | `ResolveReferences` 依赖 `MainMenu/Main`、`MainMenu/LevelScroll`、`MainMenu/Options`、`UtilityPages`。`SetPage` 联动旧状态机 | 优先保留根名与旧状态名，新布局用序列化引用。移动子节点前先迁移引用和查找路径。检查旧 Animator、GPI 状态动作是否仍改显隐、颜色或位置 |
| [独立 Prefab 目录](../UI/Menu/Prefabs) | 现有 HomeView、ChapterBrowserView、SettingsView、LevelCard 和 LegacyUtilityPages。当前 shell 序列化中 Main、LevelScroll、Options 是内部对象，唯一查到的 `m_SourcePrefab` 对应 LegacyUtilityPages，GUID `9c02d253f4e6d9549bb4085a3954759a` | **只改同名独立 Prefab 可能完全不生效**。先核对实际实例和 Override。按现有根就地改；确需抽子 Prefab 时要接回 shell、逐一验证引用。不要把备用副本也实例化 |
| [LuoLegacySettingsPanel.cs](../UI/Menu/Scripts/LuoLegacySettingsPanel.cs) | 在 GraphicPanel、ControlPanel、AudioPanel 及其子节点按名称找控件，执行绑定、刷新、本地化和重绑定 | 保留现有转换和写入路径。三组迁六组前建立旧控件→字段→新行的显式表，更新 `Initialize / Refresh / Bind* / ShowPanel / ApplyLanguage`，禁止两个控件各写一遍 |
| [LuoLegacyUtilityPanel.cs](../UI/Menu/Scripts/LuoLegacyUtilityPanel.cs) | 图鉴和记录已有筛选、行池、详情、关联跳转 | 复用查询、选中状态、行池与回调。改 [LegacyUtilityPages](../UI/Menu/Prefabs/LegacyUtilityPages.prefab) 及 shell 对它的引用 |
| [LuoLevelCardSnap.cs](../UI/Menu/Scripts/LuoLevelCardSnap.cs) | 旧关卡横向浏览、吸附与减少动态效果 | 将横向浏览保存在 B 的右栏预览内。不要整页铺满卡片，也不要改成每个场景占一个章节 |
| [进度与设置](../LuoProgressAndSettings.cs)、[游戏目录](../Resources/LuoGameCatalog.asset)、[图鉴目录](../Resources/LuoAtlasCatalog.asset) | 配置、关卡进度、独立图鉴条目有不同数据源 | 保留 ID、查询、解锁、排序与存储。UI 不反向改目录，不创建第二份清单 |

**保护现场**　先记 `git status --short`，包含未跟踪文件。既有修改视为用户工作。不要运行 `LegacyMenuPrefabBuilder`、`MenuPrefabBuilder`、`LuoLegacyUtilityPagesBuilder` 或目录生成器覆盖手工资产。不要覆盖 `Assets/Scenes/MainMenu`、旧 Options 原件、现有地图和 `UI/Menu/Art/MenuBackground.unity`。保护 .meta、引用和嵌套覆盖；不批量移除脚本、不清空全部 UnityEvent、不改运动逻辑。实施时优先用已连接 Unity MCP/CLI 检查实例，实际运行取证需按当前任务和仓库约定执行。

## 2　统一的 Unity 布局与美术交付

### 2.1　坐标与缩放

- 下表用各原图左上角为原点，x 向右、y 向下，文字 y 若标“中心”指可见字形中心。以 **1920 × 1080** 为制作基准。A 取 W=1670，B 取 W=1672，H=941。位置 `(x × 1920/W, -y × 1080/H)`，宽高同样换算；左上定位时 `anchorMin=anchorMax=pivot=(0,1)`。子对象先减父框原点，中心锚点须换算。字号以实际字面高度校准，不能直接拿截图像素当 TMP fontSize。
- 现有 shell 的 CanvasScaler 为 1920×1080、Match=1，LuoGameUI 动态画布 Match=0.5。保留两个画布现有职责。菜单内容、弹层用同一适配函数，读取各自安全区在 Canvas 内的本地矩形，取 `s=min(可用宽/1920, 可用高/1080)`，将固定比例设计区居中。不要再次套用屏幕缩放系数。背景全屏延伸，文字与标志都在安全区内。窄屏先压缩空隙，长内容滚动；超宽屏扩展背景与黑场，主视觉主体不拉伸。
- 16:9 和参考图对齐后检查 1280×720、1920×1080、2560×1440、1920×1200、2560×1080、1280×960，另查窗口实时缩放。细线按最终屏幕像素取整且至少 1 px；按钮热区在 1080p 至少 44×44，箭头图形可以更小。禁止用负间距挤字。长标题允许两行，行高随之扩展，左右区域各自滚动，页头页脚固定。
- 建议独立 `LuoMenuStyle` 资源集中配置字体、颜色、线宽、字号、时长和音效，以下均为建议起点。背景 #050505；主文字 #F7F7F5；次文字 #C4C4C4；细线白色 22–38% 不透明度；唯一 UI 强调色 #FF7900；禁用文字 #898989 配原因。彩色只出现在主画面和有意义的预览。无大色块、圆角卡片墙、科技边框、数字序号前缀和双语副标题。
- 字体先检查 `Resources/LuoFrameworkFont`、`LuoCjkFont` 和旧 UGUI Text 的 Font。样图为现代无衬线中文，普通中等字重，首页选中粗体。现有楷体回退只用于兜底；若项目缺少合适字形，准备有授权的中文黑体 Regular/Bold 和配套 TMP 资产，旧 Text 保持兼容或连同使用它的引用一起迁移。不要替换全项目字体。检查中文标点、数字、↵、‹ ›、★、英文大小写及无字形时的图标替代。分别验证 Editor 和 Player。
- 因场景较亮需要衬底时，在文字后放连续的中性灰黑遮罩，建议从 75% 不透明度开始，按最亮区域提高到可读；右侧预览在遮罩上方。高对比时接近实黑。按 B 校对时不应出现逐行灰条和紫色底板。所有非交互装饰 `raycastTarget=false`。

### 2.2　交付的美术分层

| 分层 | 来源和制作 | 缺失时 |
| --- | --- | --- |
| 首页背景与主视觉 | 优先查找已有无字分层原稿。底色、右上光束、斜向主题图、切片标记、地面反射可合为一张无 UI 的 16:9 底图；需要动效时再分层。保持 A 的左上至右下方向、顶点→三角网格→橙色采样→彩色法线→真实材质的连续过渡 | 当前两张参考是合成稿，不能据此假定有干净源文件。缺图先挂可替换槽位，沿用项目背景并压暗，单列美术缺口，视觉验收暂不通过 |
| 品牌与阶段图 | LUO 字标、两个错位细框和橙色方块分开；八个阶段各一枚透明 Sprite，中文名称实时排版，图标不烘焙标签 | 可用简单点阵、线框和立方体图形占位。不要把八个阶段写成目录数据 |
| 二级预览 | 无文字的单图，或构图和曝光一致的 A/B 图对；关卡和图鉴优先读已有资源 | 缺图时展示相关文字或原本的 PlaceholderCard，不能把主视觉或假对比充当所有技术的效果图 |
| 控件 | 单色切线、短横、角标、箭头、滑块、空心键帽、像素方块用 UI Graphic 或可缩放 Sprite。标题、标签、数值、说明、快捷键实时生成 | 无可用图标时用等价文字，仍可点击和聚焦 |

设计原图留在 `Docs~/Concepts`，不作为游戏依赖。新素材建议放 `UI/Menu/Art/Approved/`，组件放 `UI/Menu/Prefabs/Shared/`，脚本放 `UI/Menu/Scripts/`。UI 图集和大幅画面分开，透明边缘检查黑白底，不在 Resources 复制多份高清图。背景等比缩放，按图保护主体和菜单留白。**严禁用整张定稿加透明按钮、把文字烤进贴图、参考图上覆盖另一层同名控件。**

## 3　A 首页

### 3.1　排版与焦点

| 元素 | 原图定位 | 实施细节 |
| --- | --- | --- |
| 品牌 | LUO 左上 (72,91)，约 145×48；叠框范围 x231–265、y64–96 | 纯白粗体标志，橙色小像素在两框重合处。内页只用字标 |
| 主视觉 | 主体约从 (375,75) 延伸到 (1555,750)，切片约 x510、740、950；反射向下延伸 | 视觉与导航独立。左侧文字区保持暗，主视觉切片不穿字，不能跟焦点跳动 |
| 七行导航 | 左缘 x73。图示各行中心 y224、310、395、452、510、567、625 | 普通字面约 29–31 高；焦点约 62–66 高、粗体橙色，固定左缘，不加底、不换材质。选中项与相邻行间距约 86，其他行约 58 |
| 消散像素 | 图中“章节选择”右缘约 x352，像素约 x365–430、y285–335 | 跟随本地化后的末字真实边界。向右递疏、递小，少量正方形，不把整行文字溶解 |
| 八阶段 | 图标中心 x≈514、660、807、951、1097、1242、1390、1538，y833，约 54×54；文字中心 y885，高约 19 | 顶点、网格、光栅化、法线、深度、光照、折射、呈现。依次为点、线框、点阵、法线彩色、灰阶、受光、透明折射和成像立方体。图示第三项橙色，其余名称白色。默认只展示，不占键盘焦点 |

**导航实现**　复用 `MainMenu/Main` 下每个 Button 的点击事件及 `RefreshHome`。选中状态由唯一 focusIndex 驱动。设每项正常占高 58，选中占高 114，列表顶 y≈195。逐项累加占高，文字中心在各自占高的一半；选中第二项得到约 224、310、396、454、512、570、628。可以微调至原图。首尾被选中时整列总高不变。点击区跟目标布局走，字形单独 Tween；指针未移动时不因重排再次触发选择。长英文先收紧字距、再限制焦点字面到可用宽度，不能截断 CHAPTER SELECT 或压住主题图。

- 鼠标进入、方向键或手柄导航只切焦点；点击或 Submit 才执行。焦点进入用 160–190 ms EaseOut，退出 120–150 ms。以 unscaledDeltaTime 驱动，快速切换取消旧动画并由当前值继续。预建 10–16 个小方块，边长约 3–8；末字右侧 10–75 范围，180–320 ms 向右淡出，静止后保留少量如 A 的像素尾迹。关闭动态效果时立即切换，保留静态尾迹。
- 首页不显示英文副标题、选项编号、额外的底部工具栏。现成的上次游玩摘要仅在继续项聚焦且确有记录时短暂显示在列表下方。首次无存档聚焦章节选择；有有效进度可优先继续；从二级返回恢复原焦点。演示 A 时手动选中章节选择。

| 顺序与中文 | 旧对象及 LuoGameUI 入口 | 验收 |
| --- | --- | --- |
| 继续游戏 | `ContinueButton → MenuContinue` | 复用 LastLevelId、目录发布解锁与场景路径检查。无有效进度保留行并弱化，提示原因，不创建假进度 |
| 章节选择 | `ChaptersButton → ShowChapterBrowser` | 进入 B，恢复分类、章节和关卡 |
| 渲染图鉴 | `AtlasButton → MenuOpenAtlas` | 支持独立文章和关联关卡 |
| 游戏记录 | `RecordsButton → MenuOpenRecords` | 读取玩家真实记录 |
| 游戏设置 | `SettingsButton → MenuOpenSettings` | 主菜单与暂停共用同一份设置逻辑 |
| 关于游戏 | `AboutButton → MenuOpenAbout` | 将 `RefreshHome` 中文“关于 LUO”对齐定稿为“关于游戏”，保留原介绍 |
| 退出游戏 | `QuitButton → MenuQuit` | 进入退出确认，默认取消 |

## 4　B 内页公共母版

### 4.1　对齐数据

| 区域 | 参考坐标与字面 | 统一行为 |
| --- | --- | --- |
| 标题 | LUO x72 y44，约 160×54；竖线 x276 y47–91；标题 x315 y45，高约 45 | 统一 `LUO ｜ 页面标题`，无图 A 叠框。右上距右约 56、中心 y63，高约 17，等宽大写字母加字距，图示 `SETTINGS / 02` |
| 分类 | 六个标题左缘约 x78、347、605、864、1095、1340，中心 y158，高 29–31；总线 x64–1611、y192 | 水平排列，激活项橙字与 3 px 短下划线，图形页下划线 x304–457。其他白字。数量动态，长分类允许横向滚动并露出方向提示，无分类保留分隔线，别造空标签 |
| 左栏 | x75–779，y244–756，约 704 宽；七行中心 y280、354、429、501、577、647、719 | 每行约 73 高、底部 1 px 灰线，字面 28–30 高。标签 x103；左右箭头中心 x521、755，值居中 x635。滑条 x480–685，读数右对齐 x775 |
| 选中行 | 短横 x56–84，中心与文本齐平，厚约 3；抗锯齿行中心 y430 | 整行的标签、值、箭头同为橙色，字面大小不变。**内页没有首页的大字和消散特效**。短横放在 Mask 外侧或预留 20 px，防止裁掉 |
| 右栏 | 预览 x859–1604，y237–667，约 745×430，四角各约 17 px 细折线 | 左右留空约 80。无完整外框。图示左上 OFF、右上 TAA，中线 x1220，圆点中心 y481、直径约 13。非对比内容隐藏中线、圆点和 A/B 标记 |
| 说明 | x862，标题顶 y700，高约 30；正文顶 y752，高约 22 | “时间抗锯齿　TAA”，技术缩写可用橙色，正文“结合历史帧，减少边缘锯齿与画面闪烁。”使用当前字段真实说明。长文改用阅读区 |
| 页脚 | 横线 x63–1610，y831；操作中心 y878，左起 x65、x243，右对齐 x1610 | 左侧 `Esc 返回` 与次操作，右侧主操作橙色并带 ↵ 键帽。键帽细描边，小圆角。提示必须能点且快捷键真实有效。没有动作时隐藏对应槽位 |

右上小字是页面代号和**活动页签**的两位序号，非营销副标。建议 `SETTINGS / 02`、`CHAPTERS / 01`、`ATLAS / 01`、`RECORDS / 01`；无页签只显示代号。中文模式沿用 B 这一处英文标识和技术缩写；正文、菜单项与帮助提示按游戏语言单语显示。编号只用在实际关卡、词条元数据及右上定位，禁止给菜单行统一加编号。

### 4.2　建议的共享组件层级

以下是新增视图职责名，可按工程命名调整。优先将旧节点绑定到这些槽位，避免为每页复制一套样式和监听器。

```text
LuoMenuShell                              现有运行 Prefab
  BackgroundArt / ContrastScrim           背景和统一遮罩
  MainMenu/Main                           旧首页入口，使用 A
  SecondaryFrame                          共享 B，独立于会隐藏的 Main
    Header / TabStrip / TopRule
    ContentSlots
      Left  / FilterSlot / Viewport / Rows / FocusDash
      Right / PreviewSlot / Heading / Description / DetailScroll
    Footer / Back / SecondaryActions / PrimaryAction
  MainMenu/LevelScroll、MainMenu/Options、UtilityPages
                                          保留控制器与状态根，内容对齐 B 槽位
  ModalLayer                              一次只允许顶层确认接收输入
```

- 结构是职责图。旧状态根可保留原父级与本地坐标，通过公共锚点控制内容区。若选择抽取单个共享 Frame，统一由 `SetPage` 设置标题、tabs、页脚和当前内容，旧根只展示内容；不得同时显示两个页头。新页面可加到现有壳的独立根。遮罩、内容、下拉、弹层、通知的排序必须在实际两个 Canvas 中验证。
- 行模板共用 Label、ValueSlot、LeftArrow、RightArrow、Underline 和透明热区。单选/布尔用左右箭头与居中值；长列表允许点数值展开原下拉模板；连续量用 Slider 加单位；绑定行显示键帽；只读行显示值和原因，不能伪装成可调整。选中、已选标签、鼠标悬停、不可用、正在编辑分别记录。禁用行可查看说明，禁止提交。
- 左侧多于七行时仅滚动列表，焦点自动进入可见范围。额外搜索或筛选占左栏顶部一行，同时减少可见项数。普通预览按图 B；阅读态允许在同一右栏中将插图高度收至 140–210，把标题、正文、关联项放入纵向 ScrollRect。无图时直接从右栏顶开始排文字。右栏内容不跨过页脚。
- 预览分三种。①同一场景同一构图的成对截图或可靠的同步预览；②单张关卡图、插图或 HUD 示例；③纯文本和数据详情。A/B 用底层完整图和上层固定尺寸图，改变父 RectMask2D 的裁切宽，不缩放图片。分隔线起始约 48.5%，拖动范围 5–95%，圆点热区大于视觉尺寸，键盘进入对比后左右调整、Esc 退出。切行清掉旧请求并释放临时资源。无成对素材就用单图或说明，不允许同图左右写 OFF/TAA 冒充差异。离线图注“效果示意”，不要为了预览修改全局 URP 或玩家设置。

## 5　游戏设置 · 六页字段与实际接线

**先确认哪套设置在显示。** 现有 `LuoGameUI.RenderSettings()` 在菜单 Prefab 激活时调用 `RefreshLegacySettings()` 后直接返回，后面的 `SettingsTab` 循环只服务动态回退。要改的是 shell 上 Options 的实际内容与 `LuoLegacySettingsPanel`。其 `Initialize` 查找三个旧根并调用 `ShowPanel("GraphicPanel")`。先将原行和监听按字段登记，拆开“选中页签”和“旧面板对象”之间的一对一关系，再让六个标签选择各自的行集合。旧状态机保持在 Options 内，切页签不触发菜单退出。只改回退枚举不会得到图 B。

统一从 `LuoGameUI.OpenSettings` 建立草稿。首次可打开“图形”，以后优先恢复上次页签和行。切页签只换列表，不重新打开设置。每条记录需要稳定键、中文/英文、读草稿、写草稿、可用条件与原因、可选值/范围、格式化、右侧帮助与预览。优先用现有组件加适配方法，无需复制配置系统。

| 页签 | 左侧项目及现有 LuoGlobalSettingsData 字段 | 右侧预览及约束 |
| --- | --- | --- |
| 01 显示 | 显示模式 `fullscreenMode`；分辨率 `resolutionWidth/Height`；刷新率 `refreshRateNumerator/Denominator` 和兼容值 `legacyRefreshRate`；帧率上限 `legacyTargetFrameRate`；垂直同步 `vSync` | 显示当前和待应用的模式、尺寸、实际刷新率。沿用显示器可选清单，分辨率变更重算刷新率，区别 59.94 和 60 Hz。解释 VSync 与上限关系，不能静默覆盖 |
| 02 图形 | 下表七行外观；保留已有 `antiAliasing` 多重采样和 `upsamplingMethod` 升频行，超出首屏可滚动 | 对比、示意或文字按能力切换；关卡强制值和不支持项给出原因 |
| 03 声音 | 主音量 `masterVolume`、音乐 `musicVolume`、原 Shoot 音量 `effectsVolume`，0–1 显示 0–100%；字幕 `showSubtitles` | 显示百分比和真实影响范围；核对旧 Game/BGM/Shoot 与音源消费者。若仅影响射击音就按原范围命名。字幕展示一句示例。不得联动修改系统音量 |
| 04 操作 | 灵敏度 `sensitivity` 0.01–2；键盘布局 `fpsKeyboardScheme`，沿用 WASD/IJKL/ZQSD 映射；自动连跳 `autoBhop`、滚轮跳跃 `middleWheelJump`；实际动作表和 `bindingOverridesJson` | 当前动作说明、按键、冲突及取消说明。复用旧重绑定行与临时 InputActionAsset。键盘布局与自定义绑定的实际优先顺序以消费者为准。重置按键与全部恢复默认分开 |
| 05 界面 | 语言 `english`、显示速度 `showSpeed`、速度字号 `speedFontSize`（当前 UI 0.1–1）、计时 `showTimer`、移动数据 `showMovementData`、操作提示 `showTips`、自动保存检查点 `autoSave` | 右侧用隔离的 HUD 示例；自动保存放本页末的“游玩偏好”行，说明按关卡限制生效。语言切换刷新整个内页、当前下拉、键位、说明、弹窗与页脚，不写入进度 |
| 06 辅助功能 | 高对比度 `highContrast`、减少动态效果 `reduceMotion`；提供“字幕设置”“速度字号”的定位入口，指向声音、界面对应行 | 复用 `ApplyAccessibilityPreferences` 与原有背景 VFX、吸附逻辑，补齐本次新增的页面、像素尾迹、过渡和对比控制。用右栏演示同一组文字、焦点和动画变化。跨页定位保留草稿与来处，不生成第二份值 |

### 5.1　按图 B 还原图形页，避免假设置

| 原图顺序及示例 | 数据与落地条件 |
| --- | --- |
| 画质预设　‹ 自定义 › | `qualityLevel` 和工程质量表。已有档位按本地化名称显示。只有能判定与预设偏离时显示“自定义”，不要把不存在的索引存回去 |
| 渲染比例　100% | `screenPercentage`，整型 50–100，接现有运行时渲染设置。拖动更新读数和草稿，松手不等于应用 |
| 抗锯齿　‹ TAA › | `legacyAntiAliasing` 对应关闭、FXAA、SMAA、TAA。当前 `Refresh` 设置了 URP 下拉显示值，本次静态核对在 `BindDisplayControls` 未找到同名写入监听。先查嵌套脚本及持久回调，缺失才补唯一的草稿写入；追到实际相机验证。不能把下拉能展开当成已生效 |
| 各向异性过滤　‹ 开启 › | `anisotropicFiltering`。验证应用到纹理过滤，帧率值不受影响 |
| 阴影质量　‹ 高 › | 支持低、中、高与跟随预设。使用运行时管线副本调整阴影贴图分辨率，继承旧设置时沿用质量档 |
| 环境光遮蔽　‹ 开启 › | 对运行时 Renderer 副本中的已有环境光遮蔽特性生效。未配置时显示不可用原因 |
| 泛光　‹ 开启 › | 对启用后处理的相机使用临时全局 Volume，仅覆盖 Bloom 强度。缺少消费者时显示不可用原因 |
| 其后两项 | 多重采样 `antiAliasing` 复用 `GetSupportedMsaaSamples`，按关卡 `forceAntiAliasing/forcedAntiAliasing` 判断锁定；升频 `upsamplingMethod` 复用 `UpscalingIndex/UpscalingValue`，不可按显示顺序直接转枚举。TAA、TAAU、MSAA 分开验证 |

定稿的前三个新增图形控制目标为阴影质量、环境光遮蔽、泛光。实现独立可调需逐项确认资源与平台能力，再补可继承的字段、旧存档默认值、草稿、运行时实例应用、切场景恢复、重启读取和实测。原有资料不足时保留不可用原因和待办，不写死示例值，不在编辑器修改共享管线、Renderer 或 Volume 原资产。具体查 [渲染与音频](../../../../Docs/RENDERING_AND_AUDIO.md)。同样检查音量、键位布局、滚轮及每个旧偏好的实际消费者。

### 5.2　设置事务与输入

1. `GetSettingsDraftSnapshot` 读取；`UpdateSettingsDraft` 写单字段。刷新使用 SetValueWithoutNotify 或等价保护；行控件反复显示不能累积监听。旧下拉可继续提供选项、选中值和展开行为，收起外观用图 B 的箭头和值。对照旧脚本先核实是否在 OnEnable/OnValueChanged 直接落盘，必要时加草稿适配，避免绕过应用。
2. 页脚 `Esc 返回` 调 `MenuBack`，沿用当前取消草稿的语义。`R 恢复默认` 调 `ResetSettingsDraft`，确认后只改草稿。`ResetBindingsDraft` 只重置按键。`应用更改 ↵` 调 `ApplySettingsDraft`。退出草稿时取消进行中的重绑定、释放临时动作、恢复已应用的语言和辅助显示；主页与暂停入口返回各自的调用页。
3. 改显示模式走 `PreviewDisplayResolution`，沿用 **15 秒**确认。确认才提交，取消和超时走 `CloseDisplayConfirmation` 恢复显示字段，其他未提交修改仍在草稿。预览失败保留错误提示，不提交其它项。恢复默认、显示确认、退出弹层均不能绕过已有确认回调。
4. 全局偏好沿用 `LUO.GameFramework.Settings.v3` 及原 v2/v1 和旧键兼容，进度 `LUO/Progress.json`，独立阅读状态 `LUO/AtlasEntries.json`。没有新持久化需求就不变更 schema。不得把过滤器、当前焦点、示例配置或关卡临时选项写入玩家进度。保留现有删除进度流程边界，**不在新设置页脚重新加清档按钮**。

## 6　其余页面逐页落位

### 6.1　章节选择 · CHAPTERS

**结构固定为顶部分大类、左侧选章、右侧浏览本章子关卡、页脚执行。** 数据以 [LuoGameCatalog.cs](../LuoGameCatalog.cs) 的 `Category → Chapter → Level` 为准，场景路径归 Level。分类不是首页底部八个图标。下例展示布局关系，文字和计数实时读取。

```text
LUO  │  章节选择                                           CHAPTERS / 01
坐标空间与变换                 采样与抗锯齿
────────────────────────────────────────────────────────────────────
— 章节名                     完成数/总数       ┌                     ┐
  其他章节（有数据才显示）                       ‹   本章关卡预览图   ›
                                               └       1 / 2         ┘
                                               05.01a  关卡名
                                               说明、成绩、状态或解锁条件
────────────────────────────────────────────────────────────────────
Esc 返回         收藏 / 取消收藏           进入设置           开始游戏 ↵
```

- `RenderPrefabChapters → RefreshChapters` 原链继续提供数据。保留 `MenuSelectCategory / MenuSelectChapter / MenuSelectLevel`，原分类下拉映射为顶部标签，章节下拉映射为左栏。`sortOrder` 排序、`stableId` 定位、`displayNumber` 仅作内容编号。现有下拉可留作适配数据源，隐藏后不可接收焦点。
- 左栏切章，右侧只生成当前章的 Level。复用 `Scroll-Snap`、`Templates/LevelCardTemplate`、前后按钮及选中回调；卡片只显示预览，不重复四周按钮。左右或拖动吸附更新选中关卡 ID、计数、图、下方标题、进度、收藏和可用动作。首尾处理沿用原吸附规则，单关隐藏无意义的方向箭头，空章清空上次详情。切分类后旧 ID 失效就选择当前集合有效项。
- 右侧优先 `level.previewImage → chapter.previewImage → category.previewImage → 占位`。详细区读真实说明、状态、前置要求、难度、预估时长、最佳时间及技术说明。无有效值隐藏，多行内容进入右侧可滚动详情。`IsPublishedAndUnlocked` 和服务启动校验保留，锁定/未发布仍可看原因，禁用开始和进入设置。点击卡片只选择，不意外启动。
- 页脚保留收藏、`MenuOpenLevelSettings(levelId)`、`MenuStartLevel(levelId)`。开始前再核对当前 ID 和可玩性，提交一次后防重复加载。由图鉴或记录跳转时用 `MenuNavigateToLevel`，保留来源页的筛选、详情、滚动和返回路径。
- 当前数据可用作回归样本，禁止硬编码。`render.space.start-and-recovery` 下 `test.coordinate.start` / `test.coordinate.checkpoint` 分别去 Test_A / Test_B；`render.sampling.lifecycle` 下 `test.progress.finish` 去 Test_C，`render.sampling.visualization-placeholder` 没有场景，不能启动。现有目录共两大类、两章、四个 Level 项。用临时测试数据验证空章、单关、多章和超长列表，不为测试改正式目录。

### 6.2　进入设置 · ENTRY

- 复用 `RenderLevelSettings` 的数据与原 `sessionDraft`。页头“进入设置”，分类栏呈现当前章与关卡名；左栏为模式、出生位置、显示计时、显示速度、显示移动数据、显示操作提示、自动保存检查点。首版仅标准模式，按原范围显示。出生点用 `startPointId` 和 `checkpointIds` 过滤空值并去重，单个合法选项只读。
- 右栏展示当前关卡图、编号、技术说明、起点与检查点、覆盖原因。每行按 `allow*Setting`、`override*`、关卡强制值和原有效值判断，锁定时说明“本关强制显示”“本关不允许覆盖”等。未修改字段继承原逻辑，只有改过的行设置对应 override 标记。
- 返回丢弃本次临时修改；恢复全局默认用 `LuoLevelSessionOptions.From(services.Settings.Global, level)` 重建，仍保留关卡强制项；开始走 `services.StartLevel(level.stableId, false, sessionDraft)`，成功后进加载。暂停入口清楚说明重新开始的影响，不能把本次启动写成永久设置或伪装成原地继续。

### 6.3　渲染图鉴 · ATLAS

- 顶部固定“全部 / 最近 / 收藏 / 未完成”。左上工具行保留关键词搜索、分类下拉和清除。沿用 `GetAtlasRows / Matches / RefreshAtlas` 合并关卡技术内容与独立 [LuoAtlasEntry](../LuoAtlasEntry.cs)，支持已有编号、中英文、缩写及别名。分类来自两个目录，按已有逻辑合并。避免只走旧 `RenderAtlas` 而丢失独立条目。
- 左列行显示名称、简短状态，次行可显示真实编号。记录选中类型和 `entryId` 或 `level.stableId`，不能用显示编号作唯一键。当前 [独立条目目录](../Resources/AtlasEntries) 中 05.01、11.20、12.01、30.01 可作样本。特别检查 05.01 与章节同号仍各自正确。
- 右侧文章态依次显示 illustration、标题与缩写、摘要、原理、关键参数、相关术语、参考资料和关联内容。字段为空就收起该段。长文可滚动，阅读详情可返回先前位置。关卡态用预览、说明、技术笔记、进度、解锁要求。锁定先显示前置要求，不泄露隐藏文章。遵守 visible、prerequisiteLevelIds 和原解锁判断。
- 页脚“返回 / 收藏或取消收藏 / 关联内容”。多个关联用现有选项选择，关联文章在图鉴内打开并保存来路，关联关卡调用 `MenuNavigateToLevel`，无关联项隐藏动作。`MarkViewed` 只在实际打开可读条目时执行，悬停、预取、复用行不能批量标为已读。文章读写由 [LuoAtlasEntryStateStore](../LuoAtlasEntryStateStore.cs) 处理，关卡收藏仍经 Progress。空搜索结果提示清除筛选，刷新空列表同步清掉旧详情与按钮。

### 6.4　游戏记录 · RECORDS

- 顶部“最近 / 全部记录 / 收藏”。左栏首行保留分类、章节、状态三个筛选，状态含全部状态、已完成、进行中。切分类重算章节，失效值回到全部。下方按 `RefreshRecords / PassesRecordFilters` 填充可复用行，显示名称、完成状态和时间。最近沿用服务上限 50 条，保留收藏但没有成绩的情况。
- 右侧上方展示已有总览，包括可统计关卡、分类与章节完成数、收藏、最近游玩；下方展示选中关的最佳时间、上次时间、尝试次数、检查点读取、上次游玩和实际状态。不存在的用时用“—”，不能把未完成记为 0 秒。旧记录找不到目录时保留原记录与可读提示，禁用跳转。
- 页脚“返回 / 查看关卡”。使用 `OpenSelectedRecordLevel → MenuNavigateToLevel`，回退恢复原选中行。没有记录提示“还没有游玩记录”，筛选为空提示“没有符合条件的记录”，不要生成占位成绩。测试汇总不把分组 ID、独立文章和未发布项重复当作已通关关卡。

### 6.5　附属页面和完整状态

| 对应原路径 | B 的左侧或主要内容 | 右侧与页脚 |
| --- | --- | --- |
| `RenderAbout` 关于游戏 | 沿用现有项目介绍、版本、当前内容。确有资料才扩充制作与致谢 | 右栏使用主视觉单图和可滚动正文。版本读取实际来源，原有测试说明保留为开发信息。返回首页 |
| `RenderPause` 已暂停 | 继续、重新开始、读取检查点、章节信息、关卡设置、全局设置、返回章节、返回主菜单、退出游戏。超过七项滚动 | 场景背后压暗，右侧当前关卡和操作说明。无检查点按原规则禁用。继续和 Esc 恢复，离场、重启、退出保留确认，嵌套设置返回仍是暂停 |
| `RenderTechnical` 关卡信息 | 关卡编号、名称、简介、技术要点 | 右侧插图和技术笔记，场景路径仅在开发详情。缺内容显示原提示。返回原入口 |
| `RenderResults` 关卡结算 | 本次、历史最佳、尝试、检查点读取、计时来源 | 右侧当前或下一关预览，下一关用 `GetNextPlayable`，末关明确提示目录结束。保留重试、章节选择、主菜单。只展示结算结果，不再写一次通关 |
| `RenderConfirm` 确认 | B 的紧凑弹层，暗化并冻结来源页，约 680–820 设计像素宽；标题、细线、说明 | 默认焦点取消，确认必须明确操作。显示模式保留倒计时，恢复默认写明“仅修改草稿”。一次只执行一个 ConfirmAction 或回调 |
| `ShowLoading / SetLoadingProgress` 加载 | 沿用实际加载流程与 `loadingBackground`，标题、状态和细进度线沿用 B | 按真实进度显示，无进度只显示状态，不提供没有实现的取消。屏蔽底层输入，成功清理，失败转 Error |
| `RenderError` 加载失败 | 简短失败原因和恢复方式，可展开具体错误 | 仅 retryAvailable 时显示重试，保留回主菜单。不要让卡死的遮罩截获操作 |
| 通知、字幕、`Page.Play` | 通知和字幕沿用现有覆盖层，统一文字对比和边距，不替换游戏 HUD | Notification、背景与字幕不拦截点击。回到 Play 时关闭菜单遮罩、输入和焦点，检查时间、光标及玩家控制恢复 |

## 7　路由、键鼠与手柄实施细节

### 7.1　改动位置

1. 以 `LuoGameUI.Render` 现有 switch 为清单。当前 `usesPrefabPage` 仅覆盖 Main、Chapters、Settings 及有 UtilityPages 的 Atlas、Records。补齐 LevelSettings、Pause、Results、About、Technical、Confirm、Error 的展示映射，同时扩展 `LuoMenuPrefabView.ViewPage / SetPage / SetInputAllowed`。Loading 复用专项浮层，Play 保留 HUD。检查 `showMenuBackground`、headerRoot、window、footerText、backdropTint、`PresentPage` 和输入阻断的所有分支。仅扩大一个布尔条件会产生空页。
2. 将各 `RenderXxx` 中的数据、可用条件和原回调提取到绑定方法，交给对应内容视图。原方法里写死的 MakeImage、MakeText 等只作为缺少 Prefab 时的可诊断回退，不让正常路由显示旧蓝绿窗口。`LuoGameUI` 继续拥有 `Push/GoBack`、会话、确认和服务调用。私有方法用绑定委托转交，避免子视图自行重写加载、保存或暂停。
3. 保留 Main、LevelScroll、Options 的旧状态机入口。对于没有旧状态的页，只显示公共 Frame 和当前内容根。注意现有 `SetPage(Hidden)` 会停用整个 shell，不能先 Hidden 再显示它的子页。Back、刷新、外部输入变化、从关卡回主菜单都要走同一套显隐策略。确认层保留来源视图时设底层 `interactable=false` 和 `blocksRaycasts=false`，顶层拦截空白点击。
4. 每个视图一次初始化、按数据刷新、离开时解绑临时监听并取消动效。行池重新绑定前移除该行自己的旧委托，不移除其他组件的持久监听。避免捕获错误下标，以 ID 查找。记忆键建议为 page、tabId、itemId、scrollPosition、focusRegion，图鉴另存筛选和文章历史。只存在当前 UI 会话。恢复时先绑定内容、重算布局，再恢复焦点与滚动。不要为换选中项每帧重建完整页面。

### 7.2　事件消费规则

| 上下文 | 键鼠 | 手柄对应 |
| --- | --- | --- |
| 首页 | 上下、悬停切焦点，点击或 Enter 执行；Esc 沿用首页逻辑 | 上下，确认 |
| 内页 | Tab / Shift+Tab 切焦点区，页签可点；页签获焦左右切换，上下进入列表。左栏上下选行，左右调整，分组或关卡页按当前区域解释左右 | 肩键切页签，方向键移动及调值，确认或返回 |
| 设置列表 | 左右调整；数值点击或明确进入编辑时展开下拉。未在编辑中 Enter 按 B 执行应用，R 恢复默认，Esc 返回。焦点落到明确按钮时 Enter 优先执行该按钮 | 按当前焦点确认；应用与恢复在页脚均可聚焦 |
| 搜索、重绑定、展开项、预览拖动 | 先由当前编辑上下文消费按键。Esc 先取消编辑或收起，再次 Esc 才退页。输入 R 或按 Enter 确认文本时不能同时恢复设置或启动关卡 | 返回先退出局部编辑 |
| 确认、加载、外部输入 | 只让最上层消费。确认默认取消；加载阻断；控制台或对话激活时阻断菜单与快捷键 | 同一优先顺序 |

当前服务含 `StandaloneInputModule` 创建路径，框架也读取 `Keyboard.current`。先核实实际输入模块和动作映射，再补缺口。不要并存两个模块或让 Submit、Cancel 和 Update 重复执行。显式配置 Selectable 导航，手柄提示随实际绑定变化；尚未接入的键位不展示。鼠标静止时不抢键盘焦点。沿用旧悬停/确认/返回音或现成 UI AudioSource，同一事件只播一次。`SetExternalInputContextBlocked`、重绑定取消、场景切换、暂停时 timeScale 为零的情况都须测试。

## 8　分步清单与完成条件

每步只改必要文件。先用真实数据对齐样板，再推广。勾选需要代码或 Prefab 落点和可复查证据。未能运行写明原因，完成静态接线不能算运行通过。

| 编号 | 任务 | 通过条件 |
| --- | --- | --- |
| U00 | 记录工作区、启动路径、shell 实例与旧事件表，截图现有页面，清点无字素材和字体 | 能指出每块 UI 的实际来源、引用、写入者和缺失资源 |
| U01 | 建立样式、版心、字体、背景分层、共享 Frame、通用行和输入焦点 | 实例中只显示一层标题与页脚，缩放与中英文无缺字，正常画面无编辑器工具条 |
| U02 | 接入 A 和七个真实按钮、消散动效、八阶段 | 有存档/无存档、首尾与中间焦点、指针快速跨行、返回恢复均可用；输出图 A 对位截图 |
| U03 | 先做 B 的图形页，把真实草稿、七行样式、右侧预览和页脚接通 | 输出图 B 对位截图，核查 URP 与 MSAA、无假对比，禁用项有原因 |
| U04 | 完成分类、章节、子关卡浏览和进入设置 | 输出选章对位截图，A/B 同章切换，C 可定位，占位锁定，退出恢复。此时先做三页视觉校对 |
| U05 | 完成六个页签全部旧字段、辅助功能、重绑定、语言和显示确认 | 逐字段交付读→改→取消→应用→重开→实际消费者结果，明确区分不可用项 |
| U06 | 接入图鉴、记录、关于 | 独立文章、关联目标、筛选、阅读、收藏、历史、跳转返回和空态完整 |
| U07 | 迁移暂停、技术信息、结果、确认、错误、加载 | 所有 Page 均有归属，主菜单和游戏内打开设置一致，正常路径不出现旧窗口 |
| U08 | 输入、本地化、辅助显示、音效、性能与分辨率回归 | 通过下表或逐项写明待验。菜单反复开关不重复监听，不持续生成预览相机、纹理和行对象 |
| U09 | 整理引用、差异、证据并更新实际发生变化的 Docs 页面 | 记录旧脚本复用与替代原因、缺图和未实现项，检查 git diff、引用丢失、Console、必要的 Player 验证。无无关资产改动 |

### 8.1　回归场景

- [ ] **视觉**　1920×1080 捕获 A 的章节选择、B 的图形→抗锯齿，以及选章、图鉴阅读、游戏记录、辅助功能、暂停、弹层各一张。按同一画幅叠图比对，建议标题、分栏、焦点与页脚换算回原图误差 ≤ 6 px。正确值优先于样图示例，实测值与示例不同时备注。缺主视觉、字体、对比素材单独标记。
- [ ] **导航**　依次打开七入口，退出只测取消。验证 Esc 不跳两页，关卡内暂停→设置→返回仍暂停，恢复后没有鼠标穿透或玩家输入丢失。键盘、鼠标、可用手柄分别走完。切换中英文、高对比、减少动态效果，再以最小窗口和超宽复测。
- [ ] **关卡**　隔离测试进度下进入 A、B、C，覆盖继续、临时设置、检查点、重试、结算、下一关、末关返回。未发布关卡无法通过图鉴、记录、继续或快捷操作绕过。临时覆盖不污染全局。不得改测试地图或真实玩家进度来制造通过条件。
- [ ] **设置**　取消后对比原偏好；应用后重开并核对实际画面、音量、输入与 HUD。分辨率确认、取消、15 秒超时、不可用模式各验证一次。重绑定取消、冲突、恢复默认、输入法编辑和搜索按键独立测试。使用隔离测试数据和可恢复环境；没有隔离环境时只做无写入检查，列出待测。
- [ ] **图鉴与记录**　搜索 11.20、05.01、中文名和实际缩写；测零结果、未解锁、长文、收藏、从关联关卡返回。验证文章状态和关卡进度各写各的，已有历史未重置。测无记录、无成绩收藏、已失效关联。
- [ ] **稳定性**　反复切页、滚动、展开下拉、拖动对比、打开控制台、触发对话、加载失败返回。看 Console 新增错误、Missing 引用、重复回调、射线、字体、GC 与临时资源释放。区分 Editor 与独立构建结果。

### 8.2　6luna 回填模板

建议证据放同目录 `Evidence/ApprovedUI/`，文件名含步骤、页面、语言、分辨率和日期。若本轮只完成部分步骤，保留后续未勾项，下一轮直接继续。

```text
步骤与状态（未开始 / 完成接线 / 运行通过 / 部分通过 / 阻塞）
修改文件与实际 Prefab 实例路径
复用的脚本、控件、回调及删除重复绑定的位置
输入数据 → UI → 服务 → 实际消费者
环境、入口、复现操作、期望、实测与截图路径
对比 A/B 的差异、缺失素材、未覆盖内容及下一步
```

### 8.3　2026-12-16 实施记录

运行外壳为 [LuoMenuShell](../Resources/Menu/LuoMenuShell.prefab)，其中嵌套 [LuoApprovedMenuView](../UI/Menu/Prefabs/LuoApprovedMenuView.prefab)。页面接线位于 [LuoGameUI.Approved.cs](../LuoGameUI.Approved.cs)，可编辑控件由 [LuoApprovedMenuBuilder](../UI/Menu/Editor/LuoApprovedMenuBuilder.cs) 制作。原服务、目录和存储继续使用。首页和预览的无字画面来自定稿画面分离，文字及控件实时显示。

内页下划线按可见字形左右边界居中。普通页签两端各延伸 12 个设计单位，设置页按 B 的长线规格延伸 46 个单位并限制在分隔线范围内。通知使用黑底、橙色细线和白字，位于左栏底部，隐藏时停用且不拦截射线。页面切换记住本次会话内的焦点与滚动位置。首页画面在非 16:9 窗口中保留设计区比例，边缘延伸并淡出至黑底。

| 步骤 | 运行证据 |
| --- | --- |
| U00 | 核对了实际外壳、嵌套视图和服务入口。改造前完整逐页截图未保留。 |
| U01 | 共享版心、字体与行控件已接入。B 的标题、页签、分栏及前七行的文字中心和分隔线按原图测量，抽查的标题与页签边界误差在 6 像素内。六种尺寸的版心边界已用编辑器矩形计算检查。 |
| U02 | [首页](Evidence/ApprovedUI/U02-Home-Final-ZH-1920x1080-20261216.png) 已运行截图，七个入口接入现有功能。 |
| U03 | [图形页](Evidence/ApprovedUI/U03-Graphics-Final-ZH-1920x1080-20261217.png) 已运行截图。对比帧由独立 URP 样本生成，可拖动分界。阴影、AO、Bloom 写入草稿并验证运行时消费者，原共享资源保持不变。实际设置值可能与样图不同。 |
| U04 | [章节页](Evidence/ApprovedUI/U04-Chapters-Final-ZH-1920x1080-20261216.png) 已截图。隔离进度下验证 A、B、C 场景加载、检查点、重试、结算及返回。 |
| U05 | 显示、声音、操作、界面、辅助功能见 [截图目录](Evidence/ApprovedUI/)。[保存提示](Evidence/ApprovedUI/U05-Notice-Final-ZH-1920x1080-20261216.png) 已截图。验证草稿取消、应用后重开、音量和渲染设置、显示确认与超时恢复、虚拟键盘重绑定冲突和取消。单一刷新率也可展开。编辑器的显示切换不能证明独立窗口的物理显示模式。 |
| U06 | [图鉴](Evidence/ApprovedUI/U06-Atlas-Final-ZH-1920x1080-20261216.png)、[阅读](Evidence/ApprovedUI/U06-Atlas-Reading-Final-ZH-1920x1080-20261216.png)、[记录](Evidence/ApprovedUI/U06-Records-Final-ZH-1920x1080-20261216.png) 已截图。测试编号、中文、缩写、空结果、收藏、关联关卡返回和滚动恢复。 |
| U07 | [暂停](Evidence/ApprovedUI/U07-Pause-Final-ZH-1920x1080-20261216.png)、[结算](Evidence/ApprovedUI/U07-Results-Final-ZH-1920x1080-20261216.png)、[确认](Evidence/ApprovedUI/U07-Confirm-Final-ZH-1920x1080-20261216.png) 已运行截图。验证暂停进入设置并返回、恢复、加载和错误返回。 |
| U08 | [英文与高对比度](Evidence/ApprovedUI/U08-Accessibility-English-Final-1920x1080-20261216.png) 已截图。虚拟键盘、手柄和指针事件已测。反复切换页面后行池、相机与渲染纹理数量不增长。独立 Windows 窗口已测试 [1280×960](Evidence/ApprovedUI/U08-Standalone-Resize-1280x960-20261217.png)、[2560×1080](Evidence/ApprovedUI/U08-Standalone-Resize-2560x1080-20261217.png) 和 1280×720 的实时缩放。实体手柄和输入法仍需实机确认。 |
| U09 | 编译无错误。此前工作已存档于 [GitHub 分支](https://github.com/Fakeridah/LUO/tree/codex/archive-before-approved-ui-20261216)。独立 Windows 构建与运行结果见下文。 |

页面截图来自编辑器运行画面，脚本用于定位焦点及页面。首页使用隔离进度使继续按钮可用，图形页使用未保存的草稿展示参考图中的部分开关状态。画质档在可核实独立覆盖偏离当前预设时显示自定义，选择预设会清除独立阴影、环境光遮蔽和泛光覆盖。自定义不会写入档位索引。另见 [Windows 独立运行](Evidence/ApprovedUI/U08-Standalone-Home-1280x720-20261217.png)。测试使用隔离的进度和图鉴状态，设置测试后恢复原值。标题、文字和控件为实时绘制，字体字形与定稿原图仍可能有细微差异。逐像素一致尚未获得证明。


Windows Standalone 最终构建耗时约 69 秒，BuildReport 成功，0 错误、838 条警告。警告包含第三方着色器、项目代码弃用和资源导入项。独立运行日志仍出现 Trails 与 BlackGlow 的 VFX 回退着色器提示。正常进入并退出 Play Mode 后，Editor Console 当次采样为 0 错误、0 警告，脚本编译成功。

原图与运行画面的字形轮廓仍有差异。按相同画幅比较 B 的标题、页签和行文字，边界位置接近，字形笔画无法逐像素重合。定稿提供的是合成图，项目使用可编辑的实时字体。首页主体画面在抽查区域与原图的平均 RGB 绝对误差约为 1 至 2（满值 255）。上述证据不足以宣称全界面逐像素一致。实体手柄和输入法仍待实机验证。

### 2026-12-17 定稿字形与提示复核

首页导航和阶段标签、二级页标题与页签、图形行、图形预览说明和页脚使用可编辑的 TMP 字体。部分字形从定稿图测量并重建为 Unicode 轮廓，缺少的字符回退到项目中文字体。生成脚本位于 `Docs~/Tools/`，运行需要 Python、Pillow 和 fontTools。界面文字保持实时渲染。

[首页](Evidence/ApprovedUI/U02-Home-Reference-20261217.png) · [图形页](Evidence/ApprovedUI/U03-Graphics-Reference-20261217.png) · [保存提示](Evidence/ApprovedUI/U05-Notice-Reference-20261217.png) · [选章](Evidence/ApprovedUI/U04-Chapters-Reference-20261217.png) · [图鉴阅读](Evidence/ApprovedUI/U06-Atlas-Reading-Reference-20261217.png)。同目录还有显示、声音、操作、界面、辅助功能、图鉴、记录、关于和确认截图。

按原图画幅缩放并对文字亮度阈值蒙版进行比较，图形预览标题、正文、返回、恢复默认和应用更改的平滑蒙版交并比分别约为 0.924、0.827、0.828、0.845、0.763。字形边缘仍有差异，完整画面逐像素一致未达到。

本次 Unity 脚本编译无错误。六种版心尺寸、虚拟键盘与手柄导航、稳定性、图鉴搜索与关联返回已复测。指针射线在界面完成下一帧布局后命中设置行并展开下拉。测试使用隔离进度和图鉴状态。独立构建与实体手柄、输入法尚未在本次字形改动后复验。

### 2026-12-17 统一菜单字体

菜单改用 Noto Sans CJK SC Regular，首页选中项使用同族 Bold。原来的 TMP 文本可能同时使用重建字形和回退字形。编辑器逐字检查显示，原「减少动态效果」的「减少」来自 LuoReferenceText，后四字来自 LuoApprovedSans。旧文本的基线相同，字形来源不同。统一后，「减少动态效果」「高对比度」「画质预设」「渲染比例」「时间抗锯齿」均使用 LuoApprovedSans，逐字基线差为 0。Prefab 的 24 个文本组件及运行时绑定已更新，标题中 TAA 的手动基线偏移已移除。使用编辑器预览场景验证，未进入 Play Mode。

### 2026-12-17 图鉴搜索光标对齐

搜索框原使用 MidlineLeft，TMP 的 Geometry 对齐使光标围绕局部原点绘制，光标中心比字形中心高约 27 个设计单位。Prefab 与生成器的输入文字和占位文字均改为 Left。编辑器预览中，修复后光标中心为 -27，字形中心约为 -28.2，均为文本局部坐标。未进入 Play Mode。

后续发现光标和选区被搜索框底图遮挡。现在文字位于独立 TextArea 内，TMP 生成的光标和选区绘制在底图之上。编辑器预览验证了光标和选区网格及层级。设置行的勾已移除。展开的选项列表按文字宽度居中，勾紧贴当前选项文字右侧。点击文字以外的区域关闭列表。编辑器预览验证了居中位置、文字选择和空白取消逻辑。未进入 Play Mode。
