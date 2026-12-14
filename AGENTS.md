# LUO 项目协作约定

本仓库是 Unity 6.6 项目。玩家运动目标是将 GOKZ **KZTimer** 的可移植行为接入 LUO 角色及现有玩法。当前实现、用户目标和运行验证是三种不同事实；不要把代码存在、注释或历史日志当成已经达到源码一致性的证据。

## 按任务读取资料

- 项目结构、场景、依赖：[`Docs/PROJECT_MAP.md`](Docs/PROJECT_MAP.md)。
- 玩家输入、运动、碰撞、蹲、参数或 GOKZ 一致性：[`Docs/MOVEMENT.md`](Docs/MOVEMENT.md)。
- 玩家跑图以外的 GOKZ 功能、记录、回放、涂鸦和配置：[`Docs/PLAYER_FEATURES.md`](Docs/PLAYER_FEATURES.md)。
- 控制台命令、别名、输入焦点：[`Docs/CONSOLE.md`](Docs/CONSOLE.md)。
- HUD、设置、交互界面、输入重绑定：[`Docs/UI_AND_SETTINGS.md`](Docs/UI_AND_SETTINGS.md)。
- 武器、传送门、磁力枪、抓取器：[`Docs/WEAPONS.md`](Docs/WEAPONS.md)。
- 场景事件、计时与检查点：[`Docs/GAMEPLAY_AND_EVENTS.md`](Docs/GAMEPLAY_AND_EVENTS.md)。
- URP 后处理、传送门渲染、音频：[`Docs/RENDERING_AND_AUDIO.md`](Docs/RENDERING_AND_AUDIO.md)。
- Unity Editor、`luo_project` MCP、跨电脑配置：[`Docs/INTEGRATIONS.md`](Docs/INTEGRATIONS.md)。
- 尚未验证或历史遗留问题：[`Docs/OPEN_QUESTIONS.md`](Docs/OPEN_QUESTIONS.md)。
- 历史开发记录：[`Tools/AI_HANDOFF_GOKZ_UNITY_LUO.md`](Tools/AI_HANDOFF_GOKZ_UNITY_LUO.md)。它是带日期的交接日志；遇到冲突以当前代码、序列化资源和当次运行证据为准。

简单改动只读相关文件，不要求每次通读整套文档。

## 改动边界

- 修改运动规则时先定位本地 `ThirdParty/gokz-master` 与 `ThirdParty/cstrike15_src-master` 中对应分支，再追踪 Unity 中的输入、`Process → Move → Finish`、状态写回和 HUD。`ThirdParty/` 是未纳入 Git 的本机参考快照；换电脑没有它时先取得同版本来源，不凭记忆补造规则。不要把 SimpleKZ、Vanilla、bhop 或 surf 逻辑写成 KZTimer。
- `250`、`276`、`380` 等数值要按各自源码分支和测量时点解释；不得为凑现象添加无来源的全局速度截断。保留 LUO 的反向重力、失重、传送门、事件和交互连接；改动碰撞、蹲或视角时检查它们的调用方。
- 当前 `Assets/Ridah/RidahPlayer/Prefabs/Player.prefab` 的 `GokzRuntime.mode: 1`；枚举中 `1 = SimpleKz`、`2 = KzTimer`。分析运行行为前核对实际场景实例的模式覆盖值，不能只看代码默认值。
- 保护现有 Unity `.meta` GUID、Prefab/Scene 序列化引用和工作区未提交改动。不要为整理文档重命名、移动资源或清理用户文件。只在任务需要时改项目代码或资源。
- 项目特有的场景、Console、Prefab 值优先用已连接的 Unity MCP/CLI 读取；静态代码与资源引用可用 `luo_project` 或本地搜索。静态索引不证明运行时反射、动态生成对象或事件顺序。
- 不因文档中列有测试就擅自进入 Play Mode、重启 Unity 或控制桌面。根据具体任务选择最小的验证，并如实报告未运行的检查。提交、推送和对外发布遵循当前任务的明确要求。

## 完成与文档维护

运动改动至少说明：源码对应位置、Unity 实现位置、参数与单位、影响的事件/场景引用、实际验证结果和剩余差异。报告具体 tick 与速度采样点，不只写“完全一致”。行为、路径或配置改变时更新对应 `Docs/` 页面；仅有猜测时记为“待验证”，不要改写成结论。`Docs/README.md` 是文档入口。
