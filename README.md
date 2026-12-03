# 2D Vampire Survivors-like Technical Demo

一款面向 **游戏客户端开发（Game Client Engineer）** 的 Unity 2D 动作生存技术演示项目。
本项目专注于验证与呈现：**高并发实体吞吐量、面向数据设计（DOD）、高频战斗与低频业务的严格解耦，以及战斗主循环 0 GC Alloc** 的底层工程实践。

> **B 站演示视频**：[点击前往 Bilibili 观看实机与技术演示视频（含架构解析与 Profiler 压测）](https://www.bilibili.com/video/BV1GrkkzeEkZ/?share_source=copy_web&vd_source=8ccc85a1db21bde470af8bc574a1ae52)

>**Windows 试玩包下载**：[点击前往 Releases v1.0.0 下载可执行文件（解压即玩）](https://github.com/leo050225/Unity-Survivor2D-Jobs-Burst/releases/tag/v1.0.0)

---

## 核心性能指标（Development Build / Profiler 实测）

| 指标项目 | 实测表现 | 核心优化手段 |
| :--- | :--- | :--- |
| **单帧逻辑耗时** | **PlayerLoop ~1.16 ms**（实机锁定 120 FPS） | 8 个 Burst 编译 Job 多线程并行计算 + SIMD 向量化 |
| **战斗主循环 GC** | **0 B / frame** | Blittable `struct` + `NativeArray` + 0 GC 对象池 + `MaterialPropertyBlock` |
| **物理与更新开销** | **0 个 `Rigidbody2D` / 无独立 `Update()`** | 摒弃 PhysX 2D，改用空间哈希九宫格与纯数学半径平方比对 |
| **海量实体承载** | **支持数千 Native 实体同场运算** | 视锥双边界迟滞（Hysteresis）外壳动态借还，视野外仅运行纯数据 |

![Unity Profiler 性能实测截图](image-3.png)

---

## 架构设计亮点

### 1. 高频战斗层与低频 PureMVC 严格解耦
避免将高频每帧逻辑塞入 MVC 框架导致事件装箱与 GC，本项目将系统划分为两层，并以**单向 C# `Action` 事件**作为唯一通信边界：

```text
[ 高频战斗层：CombatPipelineMgr / NativeArray / Burst Jobs ]
        │  仅在低频业务节点（受击、经验满升级、死亡、整秒计时）
        ▼  通过标准 C# Action 单向抛出事件（战斗层不持有 PureMVC 引用）
[ 低频业务层：PureMVC (Facade / Command / Proxy / Mediator) ]
        │  刷新 HUD、安全冻结时间轴 (Time.timeScale = 0) 弹出升级菜单
        ▼  玩家选择强化后，通过受控接口回写至 PlayerStats / PlayerAttackController
```

* **显式依赖注入（零全局遍历）**：通过 `BattleEntry` / `StartGameEntry` 打包不可变结构体 `BattleInitContext` / `HomeInitContext` 注入 Command，彻底杜绝 `FindAnyObjectByType` 的 $O(N)$ 场景查找。
* **安全暂停与生命周期闭环**：触发升级或暂停时通过调度标志位跳过后台 Job 调度，防止 `Time.timeScale = 0` 时工作线程空转或漏调 `Complete()`；切场景离场时对称注销 Mediator 并释放所有 Native 容器。

### 2. 单帧数据闭环（Double-Buffer + Burst Jobs）
每帧由单一入口 `CombatPipelineMgr` 统一调度，所有怪物、投射物与经验水晶均以扁平化的 `NativeArray` 存储：

1. **主线程 `Update`（输入与调度）**：更新玩家 8 向纯数学位移与攻击冷却；`TimeCombatDirector` 按生存时间（DDA）在相机视野外安全环状带注入新怪数据；交换双缓冲坐标（Ping-Pong Buffer）并调度异步 Job 链。
2. **后台多线程（Burst Parallel）**：并行执行空间哈希建表、怪群追击 / 九宫格分离排斥 / 击退衰减、远程弓手与投弹兵 AI、弹道与近战扇形判定、水晶磁吸模拟及视锥边界检测，所有跨线程结果写入无锁 `NativeQueue`。
3. **主线程 `LateUpdate`（同步与具象化）**：`_pipelineHandle.Complete()` 同步完成后，依次结算伤害、敌方射击、延迟网格注销、怪物死亡与水晶微观就地聚合，最后执行视锥外壳动态穿脱并同步 Transform 与朝向。

### 3. 视锥外壳动态穿脱与空间网格聚合
* **视锥双边界迟滞（Frustum Hysteresis）**：为避免怪物在相机边缘来回抖动导致对象池频繁借还，采用内外双边界判定——跨入内边界才从 `ObjectPoolMgr` 取出 `MonsterEntity` 外壳，超出外边界才归还并维持纯 Native 数据追击。
* **经验水晶微观就地聚合（Gem Clustering）**：掉落物采用空间网格管理，单一网格内未磁吸水晶超过上限时，自动回收旧外壳并在原地融合成高阶经验水晶，确保长时战斗下实体数量可控。
* **0 GC 打击反馈与渲染细节**：自定义 URP 2D 受击闪白 Shader（配合 `MaterialPropertyBlock` 避免材质实例化 GC）、池化 World-Space TextMeshPro 伤害飘字（使用 `SetText` 实现零字符串拼接 GC），以及 Y-Sort 配合稳定 Z 偏移消除重叠闪烁。

---

## 核心脚本

| 关注主题 | 核心文件路径 | 审阅重点 |
| :--- | :--- | :--- |
| **核心管线调度** | [`Assets/Scripts/Core/CombatPipelineMgr.cs`](Assets/Scripts/Core/CombatPipelineMgr.cs) | 双缓冲、8 个 Job 依赖防写入冲突、视锥迟滞外壳同步、水晶就地聚合 |
| **时间轴动态刷怪** | [`Assets/Scripts/Core/TimeCombatDirector.cs`](Assets/Scripts/Core/TimeCombatDirector.cs) | 随时间阶梯成长（DDA）、视野外安全环状生成带、软硬上限熔断 |
| **多线程 Jobs** | [`Assets/Scripts/Jobs/`](Assets/Scripts/Jobs/) | `BuildSpatialHashJob`、`MonsterLocomotionJob`、`ProjectileSimulationJob`、`GemSimulationJob` 等 8 个 Burst Job |
| **DOD 数据与配表** | [`Assets/Scripts/Data/MonsterData.cs`](Assets/Scripts/Data/MonsterData.cs) / [`MonsterConfigTable.cs`](Assets/Scripts/Data/Config/MonsterConfigTable.cs) | `enum : byte` 内存对齐、Blittable `struct` 与静态配置表分离 |
| **0 GC 对象池** | [`Assets/Scripts/Pool/ObjectPoolMgr.cs`](Assets/Scripts/Pool/ObjectPoolMgr.cs) | 战前预热与运行时零 `Instantiate` / `Destroy` 借还管理 |
| **PureMVC 与显式注入** | [`Assets/Scripts/BattleEntry.cs`](Assets/Scripts/BattleEntry.cs) / [`BattleInitContext.cs`](Assets/Scripts/BattleInitContext.cs) / [`InitBattleCommand.cs`](Assets/Scripts/PureMVC/Controller/InitBattleCommand.cs) | `readonly struct` 上下文显式注入、低频事件绑定与离场清理 |
| **0 GC 渲染与飘字** | [`Assets/Scripts/Shader/URP2D_SpriteHitFlash.shader`](Assets/Scripts/Shader/URP2D_SpriteHitFlash.shader) / [`DamageNumberManager.cs`](Assets/Scripts/Entity/DamageNumberManager.cs) | `MaterialPropertyBlock` 受击闪白与零字符串分配 TMP 飘字池 |

---

## 项目脚本目录结构

```text
Assets/Scripts/
├── Core/               # 战斗核心管线 (CombatPipelineMgr) 与时间轴刷怪导演 (TimeCombatDirector)
├── Jobs/               # 8 个 Burst 编译多线程模拟 Job（空间哈希、移动、AI、弹道、近战、水晶、视锥）
├── Data/               # Blittable 运行时结构体、跨线程请求与静态配置表 (Config/)
├── Config/             # 升级选项静态配置表 (LevelUpConfigTable)
├── Entity/             # 轻量化表现层外壳（Player / Monster / Projectile / Gem / DamageNumber，无独立 Update）
├── Pool/               # 通用 0 GC 对象池管理器 (ObjectPoolMgr)
├── PureMVC/            # 低频业务层（AppFacade / Constants / Controller / Model / View）
├── UI/                 # 纯视图层 View 组件（无 PureMVC 依赖，仅暴露 Action 事件）
├── Shader/             # 自定义 URP 2D 受击闪白 Shader 与材质
├── Tools/              # 空间哈希网格工具 (SpatialHashUtils)
└── *Entry.cs / *Context.cs  # 场景装配入口与显式依赖注入上下文
```

---

## 美术资源与版权声明

本项目所使用的 2D 美术素材来源于 **[itch.io](https://itch.io/)** 的第三方创作者资源。为遵守素材授权协议与商用字体版权规范，本公开仓库已通过 `.gitignore` 排除 `Assets/ArtRes/`（Sprite 贴图素材）与 Windows 系统字体文件（`.ttc`），**仅公开完整代码、架构配置与项目骨架供技术审阅**。

* 若直接 Clone 本仓库并在 Unity 中打开，所有 C# 脚本均可正常编译，但场景与 Prefab 上的部分 Sprite 会显示为缺失状态。
* 如需查看完整实机画面、Profiler 压测表现或亲自试玩，请点击顶部的 **B 站演示视频** 观看，或前往 **[Releases v1.0.0](https://github.com/leo050225/Unity-Survivor2D-Jobs-Burst/releases/tag/v1.0.0)** 下载打包好的 Windows 可执行文件。

---

## 开发环境

* **Engine**：Unity 6.5（`6000.5.6f1`，Universal Render Pipeline 2D）