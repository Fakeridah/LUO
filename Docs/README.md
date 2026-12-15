# LUO 文档入口

这套文档是项目导航与协作记忆，不是对全部代码或 GOKZ 完整移植的认证。按当前任务选读：

| 要处理的事 | 先读 |
| --- | --- |
| 了解项目范围、Unity 版本、场景和依赖 | [PROJECT_MAP.md](PROJECT_MAP.md) |
| 分对话实施游戏框架、主菜单、选关、进入设置、存档与结算 | [GAME_FRAMEWORK_CHECKLIST.md](GAME_FRAMEWORK_CHECKLIST.md) |
| 沿用旧主菜单与横向选关外观，保留现有关卡、设置和图鉴 | [菜单整合清单](../Assets/Ridah/GameFramework/Docs~/MENU_INTEGRATION_CHECKLIST.md) |
| 交接 MainMenu 全部配置、旧控件脚本复用、关卡字段、渲染、声音、图鉴和记录 | [MainMenu 功能与接线方案](../Assets/Ridah/GameFramework/Docs~/MAINMENU_SPEC.md) |
| 排查运动、速度、蹲、碰撞、重力和源码一致性 | [MOVEMENT.md](MOVEMENT.md) |
| 查 GOKZ 玩家功能、涂鸦、统计、记录、回放和持久化 | [PLAYER_FEATURES.md](PLAYER_FEATURES.md) |
| 查控制台启动、命令、别名与输入焦点 | [CONSOLE.md](CONSOLE.md) |
| 查 HUD、选项、重绑定、菜单和其它 UI | [UI_AND_SETTINGS.md](UI_AND_SETTINGS.md) |
| 查玩家武器数组、传送门、激光、磁力和抓取 | [WEAPONS.md](WEAPONS.md) |
| 查场景事件、区域、检查点、PlayerAction | [GAMEPLAY_AND_EVENTS.md](GAMEPLAY_AND_EVENTS.md) |
| 查 URP 后处理、传送门画面、音频和字幕 | [RENDERING_AND_AUDIO.md](RENDERING_AND_AUDIO.md) |
| 查渲染管线主题玩法构想、阶段分类和技术索引 | [RENDER_GAME_DESIGN.md](RENDER_GAME_DESIGN.md) |
| 逐项审阅渲染游戏选题，区分独立、组合、需可视化与工程参考 | [RENDER_CHAPTERS.md](RENDER_CHAPTERS.md) |
| 查渲染技术完整索引，含硬件和工程实现 | [RENDER_TOPICS.md](RENDER_TOPICS.md) |
| 配置/使用项目 MCP 与 Unity Editor | [INTEGRATIONS.md](INTEGRATIONS.md) |
| 接手待办和历史问题 | [OPEN_QUESTIONS.md](OPEN_QUESTIONS.md) |

长期执行约定见仓库根目录 [AGENTS.md](../AGENTS.md)；逐日历史见 [AI_HANDOFF_GOKZ_UNITY_LUO.md](../Tools/AI_HANDOFF_GOKZ_UNITY_LUO.md)。历史日志中出现的路径和结果应与当前文件重新核对。

文档中省略 `Assets/Ridah/` 前缀的 `RidahPlayer/`、`RidahUI/`、`RidahWeapons/` 等路径均相对 `Assets/Ridah/`。

## 事实等级与更新方式

- **代码/配置已确认**：给出当前文件或序列化资源的路径，只说明它实际做了什么。
- **运行已验证**：记录具体 Unity 版本、场景、输入、采样时点与结果；没有当次证据就不写“通过”。
- **目标/待验证**：用户期望或旧日志中的未复测问题，不能当作当前缺陷根因。

新增功能时把入口与关键依赖写进对应主题文档；改行为时更新原有条目，避免累积相互矛盾的旧结论。这里不复制大段源码，也不要求 AI 每次阅读所有文件。最近一次静态核对：2026-12-14；本次未进入 Play Mode。
