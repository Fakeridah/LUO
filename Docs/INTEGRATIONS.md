# 工具、输入与外部连接

## 两种 MCP 的职责

- `luo_project`：`Tools/LUOProjectMCP/server.py` 提供只读、调用时重新扫描的代码与资源索引。可用 `project_overview`、`find_feature`、`search_code`、`trace_symbol`、`find_asset_references`、`read_source`、`find_console_commands`、`get_working_tree` 等工具。新增代码通常无需手动重建索引；中文别名可更新 `feature_aliases.json`。详见 [MCP README](../Tools/LUOProjectMCP/README.md)。
- Unity Editor MCP/CLI：读取当前打开的场景、对象、组件、Console 与编译状态；适合核对运行中 Editor 的事实。不要把静态索引结果当作实时场景状态，也不要把 Editor 中的临时值当作已保存资源。

新电脑克隆后，在项目根目录运行 `powershell -ExecutionPolicy Bypass -File Tools/LUOProjectMCP/setup.ps1`；需要 Python 3.9+。脚本会生成机器本地 `.codex/config.toml`，Unity CLI 可用时还配置 Editor MCP；重启 Codex 后检查 MCP 是否列出。`.codex/config.toml` 含绝对路径，按根 `.gitignore` 排除，不应复制到另一台电脑当作通用配置。

## 玩家输入与事件

控制台的启动、别名、命令流和输入焦点详见 [CONSOLE.md](CONSOLE.md)；UI 选项见 [UI_AND_SETTINGS.md](UI_AND_SETTINGS.md)，玩家武器引用见 [WEAPONS.md](WEAPONS.md)。

`Assets/Ridah/RidahPlayer/RidahPlayerInput.inputactions` 定义 Jump（空格）、Crouch（左 Ctrl）、PaintHold（P）等动作；滚轮上滑跳跃由 `LZM.IsWheelUp` 额外读取。`LZM` 把输入缓存为每 tick 的 `MoveData.Buttons`。控制台可见时 `LZM.HandleConsoleToggle` 停用玩家输入并清空缓存，关闭时恢复原状态。改绑定前同时核对 `.inputactions`、`LZM` 和实际 Prefab，不只看其中一处。

`GokzRuntime.cs` 管理模式、计时、关卡/检查点、存点、传送和事件；`GokzPlayerFeatures.cs` 汇集跳跃统计、涂鸦、本地记录、回放、聊天、竞速等玩家功能。`GokzConsoleCommand.cs` 接入 `ExternalPackages/net.peeweek.console`。新增命令先查已有目录与注册机制；改运动或传送时检查这些订阅与 HUD 的数据来源。`GokzPortManifest.cs` 是代码内的移植清单，其条目不构成运行时对等证明。

框架游玩期间，`LuoGameServices` 把 Console 和 HeneGames 对话管理器状态合并为外部输入上下文，与暂停页共用 `PlayerInput`、GOKZ 快捷功能和玩家重置热键的屏蔽/恢复流程；`LuoGameUI` 同时忽略 Escape 并关闭自身 Canvas 的交互。运行时焦点和对话键位仍需 Play Mode 验收。

## 可复现性提醒

`Packages/manifest.json` 使用相对本地包路径，`ExternalPackages/` 必须与项目一起存在。Git 跟踪范围由根 `.gitignore` 决定；机器本地 `ThirdParty/` 参考快照和 `.codex/config.toml` 不在仓库中。克隆后若某组件或包缺失，先核对 Git 文件、`.meta` GUID、Package 导入与 Editor Console，再判断代码错误。

## 游戏框架资源生成和 Editor 审计

`Tools/BuildLuoFrameworkAssets.cs` 通过 Unity Editor API 建立 `LuoGameCatalog.asset`、输入动作 Resources 副本、五个框架场景和材质，并把新入口放到 Build Settings 前部，同时保留原有场景及 enabled 状态。不要手改 Unity 序列化 YAML 来替代它。重建和结构审计命令：

```powershell
unity command "script run" --project-path "<LUO 项目绝对路径>" --file "Tools/BuildLuoFrameworkAssets.cs" --entry "LUO.EditorTools.BuildLuoFrameworkAssets.Build" --timeout 180 --json
unity command "script run" --project-path "<LUO 项目绝对路径>" --file "Tools/BuildLuoFrameworkAssets.cs" --entry "LUO.EditorTools.BuildLuoFrameworkAssets.Audit" --timeout 180 --json
unity command "script recompile_status" --project-path "<LUO 项目绝对路径>" --json
unity command "build get_settings" --project-path "<LUO 项目绝对路径>" --json
```

`Audit` 在临时 additive 打开生成场景后检查目录数量/稳定数据、构建列表、旧 Test1 保留、Boot/Menu 组件、三张测试图的玩家与模式，然后恢复 Editor 原场景集合。它只审计序列化和编辑器结构，不进入 Play Mode，也不能证明场景切换、输入焦点或运行事件实际执行成功。当前 LUO 框架的 Play Mode 往返验收仍需单独安排。

## Play Mode 与编译

项目启用 Enter Play Mode Options，禁用 Domain Reload 和 Scene Reload。修改或重新导入 C# 仍会编译并重载程序集。禁用域重载后，静态字段和事件不会自动重置，新增静态状态需显式清理。参见 [Unity Domain Reload 说明](https://docs.unity3d.com/6000.0/ScriptReference/EnterPlayModeOptions.DisableDomainReload.html)。

2026-12-16 编辑器曾出现大量无归属的 `FallbackEditorWindow` 和旧的 uGUI `Selectable.OnDisable` 异常。已清理无归属、未保存的失效窗口，清空前日志保存在本机 `Logs/LUO-Editor-Console-20261216-before-cleanup.json`。清理后 Console 采样为 0 错误。尚未执行 Play Mode 往返验证。

本机示例资源中的 `Autosave.cs` 曾在进入运行时保存所有场景和资源，现仅保存 Superlemonal 示例的已修改活动场景。此文件被 Git 忽略，重新导入该示例后需检查该修改。VFX Graph 的“Compiling / Collecting dependencies”来自包的表达式图编译，旧图加载时可能升级并输出大量槽位重同步日志。尚未批量改写原始 VFX 图，也未运行游戏验证退出耗时。相关日志保存在 `Logs/LUO-Editor-Console-20261216-autosave-compile.txt`。
