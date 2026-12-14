# 待验证事项与交接

以下是带日期的交接状态，**不是**本次运行后确认仍存在的全部缺陷。最近一次静态核对为 2026-12-14；未运行 Unity 或 Play Mode。处理时先复现并更新状态，避免依据过期日志覆盖已经有效的实现。

| 主题 | 当前可确认的边界 | 下一次需要的证据 |
| --- | --- | --- |
| 运行模式与 KZTimer 目标 | `Player.prefab` 当前 `mode: 1`，代码枚举定义 `1 = SimpleKz`、`2 = KzTimer`；这是已确认的配置差异 | 核对当前场景实例是否覆盖 Prefab 值、运行时 `GokzRuntime.Mode` 和预期测试模式；之后再解释速度结果 |
| 旧设置与运动入口 | `GraphicOption.middleWheelJump/autoBhop` 在设置 UI 中读写，当前 `LZM.IsWheelUp` 和 `SourceMovementCore` 分别走直接滚轮输入与 `GokzModeSettings.autoBhop` | 确认用户希望旧 Toggle 控制哪些模式，再按模式规则接线并实测；不能先假定 UI 开关已生效 |
| 音量 Slider | `BGMVolumeSlider`、`ShootVolumeSlider` 初始化读分类音量，却在回调中写 `gameVolume`；代码读写不一致 | 检查场景 UI 引用、实际分类音源和 PlayerPrefs 后修复对应写入 |
| 控制台与独立武器输入 | `LaserWeapon`、`MagnetGun` 直接读鼠标，未在自身输入函数里统一检查 `ConsoleInputBlocked` | 控制台开启时分别测试激光/磁力；若仍作用，沿这些回调修复 |
| 控制台命令目录资源 | `ConsoleCommandCatalogWindow` 会建 `Assets/Resources/LUOConsoleCommandCatalog.asset`；当前未扫描到该文件，且 `Assets/Resources/` 不在 Git 白名单 | 若要共享自定义命令名，确认资源存在、加载成功及 `.meta` 随仓库同步 |
| KZTimer 整体一致性 | `SourceMovementCore`、模式参数和部分 Editor 测试存在；本机缺 MovementAPI runtime，代码注释不能证明逐 tick 完全等价 | 指定动作序列下的 GOKZ 与 Unity 逐 tick 状态、碰撞命中和 HUD 采样对照 |
| 地面、起跳速度与蹲 | 当前代码有预加速、HitPerf、蹲状态和 hull/眼位分支；本次未复测 `276`、`380`、落地蹲停步或空中蹲视角 | 明确地面/起跳采样时点、模式、Perf、输入、地面参数和实测结果 |
| 零厚度地面、窄缝和坡面 | 2026-11-20 至 11-25 交接日志记载修正与未确认的运行效果 | 在相同 Collider/Layer、同一碰撞点复现；记录 trace、法线、起始穿透和帧结果 |
| 传送门递归黑条与重叠洞口 | 2026-11-24/25 日志记载了未完成运行验证的渲染/碰撞改动，黑条根因未定 | 同一帧比较递归 RT 与最终合成、Prefab/Scene 当前引用、传送时碰撞结果 |
| 涂鸦 Decal | 2026-11-19 日志称脚本编译通过，未目测 Play Mode 外观 | 当前 URP Renderer、材质、P 键动作和场景视觉结果 |
| 控制台输入焦点 | 2026-12-11 日志称脚本编译通过，未进行 Play Mode 验证 | 打开/关闭控制台、按键缓存与玩家输入恢复的实际行为 |
| GOKZ teleport menu/checkpoint | 菜单已改为左侧中部英文六项，无 Undo；普通 checkpoint 不存速度，写入前检查地面/梯子及本地映射的 bhop/teleport 条件；尚未进行 Unity 编译或 Play Mode 运行 | 实机确认屏幕布局、数字键是否与其它输入冲突、地面/梯子保存与读取、暂停恢复、起点重启和触发时间窗 |

历史细节和当时采取/撤回的办法见 [交接日志](../Tools/AI_HANDOFF_GOKZ_UNITY_LUO.md)。新问题请记录“复现步骤 → 代码/资源路径 → 预期与实际 → 验证日期/环境”；确认修复后更新对应主题页面并移除这里的过期条目。不要把待验证的原因写成已确认的根因。
