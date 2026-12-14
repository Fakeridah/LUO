# 武器、传送门与物体交互

玩家的武器类型应以 Prefab 序列化引用判断。`Assets/Ridah/RidahPlayer/Prefabs/Player.prefab` 继承 `Assets/Ridah/RidahPlayer/RidahFPS.prefab`；`LZM.weapon` 在基 Prefab 有两项，在子 Prefab 扩为 **五项**。下表已按 `.meta` GUID 对应到脚本；这是 Prefab 配置，不证明当前场景实例一定启用了每一项。

| 数组位置 | 类型与代码 | 当前作用与输入路径 |
| --- | --- | --- |
| 0 | `ParticleWeapon`：`RidahWeapons/DecalWeapon/ParticleWeapon.cs` | 蓝/橙粒子发射和射击音频；继承 `WeaponController` 的 `primary` / `secondary` 状态，在 `UpdateWeapon` 中调发射率 |
| 1 | `ParticleBullet`：`RidahWeapons/DecalWeapon/ParticleBullet.cs` | 单路粒子弹和音频；`UpdateWeapon` 调整粒子发射率；`OnParticleCollision` 当前函数体为空 |
| 2 | `PortalPlacement`：`RidahWeapons/Portal/Scripts/PortalPlacement.cs` | `FirstRoom` 动作 `PortalPrimary` / `PortalSecondary`，同时直接读取鼠标与手柄；射线命中后按 Layer mask、`placeEabled` 和冷却条件调用 `Portal.PlacePortal` |
| 3 | `LaserWeapon`：`RidahWeapons/Laser/Assets/scripts/LaserWeapon.cs` | 鼠标左键持续激光；`isWeapon` 控制武器/固定触发激光分支，射线、反射和 VFX 在自身 `Update` / `drCast` 中处理 |
| 4 | `MagnetGun`：`RidahWeapons/Magnet/UnityMagnets-master/Assets/Scripts/Magnet/MagnetGun.cs` | 左键调用 `MagnetRepulse`、右键调用 `MagnetAttract`；作用于附近 `Magnet` 刚体，同时直接修改 `LZM.Player.MoveData.Velocity` |

## 共用控制与分歧

`RidahWeapons/DecalWeapon/WeaponController.cs` 定义 `lockShoot`、主/副/中键状态与 `UpdateWeapon`。`LZM.FixedUpdate` 遍历激活的 `weapon` 项并调用 `UpdateWeapon`；`RidahPlayer/Gameplay/PlayerAction.cs` 的 `LockShoot` 遍历数组并写每项的 `lockShoot`。但传送门、激光和磁力枪还有自己的 `Update` / `FixedUpdate`，不能假设所有射击都只在 128 tick 的 `UpdateWeapon` 中发生。`lockShoot` 在这里是允许射击的门控值，名称容易误读。

`PortalPlacement` 显式检查 `LZM.ConsoleInputBlocked`，基类 `WeaponController.Update` 也检查。`LaserWeapon` 和 `MagnetGun` 的直接鼠标读取路径没有在各自函数里统一调用该检查；控制台输入焦点问题要沿具体武器核对。磁力枪还会外加玩家速度，所以排查 GOKZ 速度时须排除武器主动作用，不能将其算作普通 `GroundMove`。

## 传送门子系统

`PortalPair.cs` 在 `Awake` 查找两个 `Portal` 子组件；`PortalPlacement` 负责发射与可放置位置判定；`Portal.cs` 负责门的放置、墙体 carve、碰撞过滤、玩家/物体过门及空间映射。`PortablePlayer.cs` 管玩家穿越时视角/眼位，`PortalableObject.cs` 管物体穿越，`PortalTransformMath.cs` 提供映射数学。`SourceMovementCore` 会调用 `Portal` 的移动碰撞与出口函数，因此改门洞碰撞时必须验证玩家盒体扫掠、窄缝、坡面和过门后的 grounded/速度。

画面由 `Portal/Scripts/Original/RecursivePortal/RecursivePortalCamera.cs` 生成递归视图，`PortalApertureRendererFeature.cs` 合成洞口，`ViewModelRendererFeature.cs` 处理视图模型。`Original` 是路径名，**不能仅凭路径认为该脚本未使用**；当前交接日志明确将递归相机列为实现入口。相关 Prefab 在 `Portal/Prefabs/RecursivePortal/`，准星由 `Crosshair.cs` 更新。

## 其它武器资源与抓取

`RidahWeapons/DecalProjector/` 有 Decal、投射器和 `Weapon.prefab`；`RidahWeapons/DecalWeapon/` 有其它粒子/传送门枪外观 Prefab；`Laser/`、`Magnet/` 也包含示例/配套 Prefab。资源存在不等于已被当前玩家数组引用。`RidahPlayer/Movement/GokzPistol.cs` 是 GOKZ 本地可选功能，未在上述五项武器引用表中。

`RidahWeapons/SuperPicker/Scripts/holdObject/SuperEnginal.cs` 是独立抓取/缩放交互，不在 `LZM.weapon` 五项数组中。它按射线、Layer/Tag、刚体和视角处理目标，`PlayerAction.CleanSuperTarget` 也直接触达它。诊断抓取穿模或物体过门时，连同 `SuperProp.cs`、`PortalableObject.cs` 和 Unity Layer 碰撞矩阵检查。

## 修改时最少核对

先确定当前场景使用的玩家实例及是否覆盖嵌套 Prefab；再查 `weapon` 数组、目标武器是否激活、`lockShoot`、其自有输入回调、受影响的 Collider/Layer、音频/VFX 与事件。若改武器对角色的速度或位置写入，记录是在 `Update`、`FixedUpdate` 还是 `LZM.UpdateMovement` 前后发生。只列武器脚本类型不足以判断运行中的行为。
