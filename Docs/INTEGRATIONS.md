# 工具、输入与外部连接

## 两种 MCP 的职责

- `luo_project`：`Tools/LUOProjectMCP/server.py` 提供只读、调用时重新扫描的代码与资源索引。可用 `project_overview`、`find_feature`、`search_code`、`trace_symbol`、`find_asset_references`、`read_source`、`find_console_commands`、`get_working_tree` 等工具。新增代码通常无需手动重建索引；中文别名可更新 `feature_aliases.json`。详见 [MCP README](../Tools/LUOProjectMCP/README.md)。
- Unity Editor MCP/CLI：读取当前打开的场景、对象、组件、Console 与编译状态；适合核对运行中 Editor 的事实。不要把静态索引结果当作实时场景状态，也不要把 Editor 中的临时值当作已保存资源。

新电脑克隆后，在项目根目录运行 `powershell -ExecutionPolicy Bypass -File Tools/LUOProjectMCP/setup.ps1`；需要 Python 3.9+。脚本会生成机器本地 `.codex/config.toml`，Unity CLI 可用时还配置 Editor MCP；重启 Codex 后检查 MCP 是否列出。`.codex/config.toml` 含绝对路径，按根 `.gitignore` 排除，不应复制到另一台电脑当作通用配置。

## 玩家输入与事件

控制台的启动、别名、命令流和输入焦点详见 [CONSOLE.md](CONSOLE.md)；UI 选项见 [UI_AND_SETTINGS.md](UI_AND_SETTINGS.md)，玩家武器引用见 [WEAPONS.md](WEAPONS.md)。

`Assets/Ridah/RidahPlayer/RidahPlayerInput.inputactions` 定义 Jump（空格）、Crouch（左 Ctrl）、PaintHold（P）等动作；滚轮上滑跳跃由 `LZM.IsWheelUp` 额外读取。`LZM` 把输入缓存为每 tick 的 `MoveData.Buttons`。控制台可见时 `LZM.HandleConsoleToggle` 停用玩家输入并清空缓存，关闭时恢复原状态。改绑定前同时核对 `.inputactions`、`LZM` 和实际 Prefab，不只看其中一处。

`GokzRuntime.cs` 管理模式、计时、关卡/检查点、存点、传送和事件；`GokzPlayerFeatures.cs` 汇集跳跃统计、涂鸦、本地记录、回放、聊天、竞速等玩家功能。`GokzConsoleCommand.cs` 接入 `ExternalPackages/net.peeweek.console`。新增命令先查已有目录与注册机制；改运动或传送时检查这些订阅与 HUD 的数据来源。`GokzPortManifest.cs` 是代码内的移植清单，其条目不构成运行时对等证明。

## 可复现性提醒

`Packages/manifest.json` 使用相对本地包路径，`ExternalPackages/` 必须与项目一起存在。Git 跟踪范围由根 `.gitignore` 决定；机器本地 `ThirdParty/` 参考快照和 `.codex/config.toml` 不在仓库中。克隆后若某组件或包缺失，先核对 Git 文件、`.meta` GUID、Package 导入与 Editor Console，再判断代码错误。
