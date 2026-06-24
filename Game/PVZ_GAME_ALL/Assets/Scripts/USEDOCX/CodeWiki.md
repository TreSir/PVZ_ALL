# PVZ_ALL Code Wiki

> 植物大战僵尸（Plants vs Zombies）整合版 —— 基于 Unity 的模块化 2D 游戏框架代码百科
>
> - **引擎版本**：Unity 2022.3.42f1c1
> - **渲染管线**：Universal Render Pipeline (URP) 14.0.11
> - **序列化**：Newtonsoft.Json (com.unity.nuget.newtonsoft-json 3.2.2)
> - **测试框架**：Unity Test Framework 1.1.33
> - **代码根目录**：`Assets/Scripts/`

---

## 目录

1. [项目概述](#1-项目概述)
2. [整体架构](#2-整体架构)
3. [目录结构](#3-目录结构)
4. [程序集与依赖关系](#4-程序集与依赖关系)
5. [启动流程](#5-启动流程)
6. [核心模块详解](#6-核心模块详解)
   - 6.1 [GameBase 基础层](#61-gamebase-基础层)
   - 6.2 [Core 启动模块](#62-core-启动模块)
   - 6.3 [Config 配置模块](#63-config-配置模块)
   - 6.4 [EventBus 事件总线](#64-eventbus-事件总线)
   - 6.5 [SourceLoad 资源加载](#65-sourceload-资源加载)
   - 6.6 [ObjectPool 对象池](#66-objectpool-对象池)
   - 6.7 [DataManager 数据管理](#67-datamanager-数据管理)
   - 6.8 [Audio 音频模块](#68-audio-音频模块)
   - 6.9 [UI 界面模块](#69-ui-界面模块)
7. [关键类与函数索引](#7-关键类与函数索引)
8. [设计模式总览](#8-设计模式总览)
9. [项目运行方式](#9-项目运行方式)
10. [测试](#10-测试)
11. [扩展指南](#11-扩展指南)
12. [已知优化项](#12-已知优化项)

---

## 1. 项目概述

PVZ_ALL 是一款以「植物大战僵尸」为题材的 2D 游戏整合工程。项目重点并非游戏玩法本身，而是搭建一套**可复用、模块化、接口驱动**的 Unity 游戏框架。所有业务代码通过 `.asmdef`（Assembly Definition）拆分为相互独立的程序集，每个程序集拥有独立命名空间与显式依赖声明。

框架核心特点：

- **反射自动发现系统**：新增系统无需手动注册，`GameInitializer` 通过反射扫描所有实现 `IGameSystem` 的类并按优先级初始化。
- **接口驱动的生命周期**：`IGameSystem` 及其扩展接口（`Preload` / `Update` / `LateUpdate`）统一管理系统初始化、帧更新与关闭。
- **配置中心化**：所有运行参数集中于 `GameSettingConfig`（ScriptableObject），通过 `DataManager` 统一加载与缓存。
- **对象池贯穿全局**：从音频源到 UI 面板均使用对象池复用，降低 GC 压力。
- **事件总线解耦**：基于观察者模式的 `EventBus` 提供线程安全的发布订阅。

---

## 2. 整体架构

### 2.1 分层架构图

```
┌─────────────────────────────────────────────────────────────────┐
│                        GameBase (基础层)                         │
│            IGameSystem 接口 / MonoSingleton<T> 基类              │
│                    (无外部依赖，最底层)                            │
└───────────────────────────┬─────────────────────────────────────┘
                            │
         ┌──────────────────┼──────────────────┬──────────────────┐
         │                  │                  │                  │
         ▼                  ▼                  ▼                  ▼
┌─────────────┐    ┌─────────────┐    ┌─────────────┐    ┌─────────────┐
│   Config    │    │ SourceLoad  │    │  ObjectPool │    │  EventBus   │
│  (配置层)    │    │  (资源层)    │    │  (池化层)   │    │  (事件层)   │
│  无依赖     │    │   无依赖     │    │  →GameBase  │    │   无依赖    │
└──────┬──────┘    └──────┬──────┘    └──────┬──────┘    └─────────────┘
       │                  │                  │
       └──────────────────┼──────────────────┘
                          │
         ┌────────────────┴────────────────┬────────────────┐
         │                                 │                │
         ▼                                 ▼                ▼
┌─────────────────┐              ┌─────────────────┐ ┌─────────────────┐
│     Audio       │              │       UI        │ │   DataManager   │
│   (音频系统)     │              │    (UI系统)     │ │  (数据管理)     │
│  →多模块依赖     │              │  →多模块依赖     │ │ →GameBase,Config│
└────────┬────────┘              └────────┬────────┘ └────────┬────────┘
         │                                 │                   │
         └────────────────┬────────────────┴───────────────────┘
                          │
                          ▼
              ┌─────────────────────┐
              │        Core         │
              │   (初始化系统)       │
              │  GameInitializer    │
              │  反射发现所有系统     │
              └─────────────────────┘
```

### 2.2 架构评级

整体评级 **A 级（优秀）**：模块化、接口驱动、职责清晰、依赖合理、可扩展性强。

| 模块 | 评级 | 核心优势 |
|------|------|----------|
| Core | A | 反射自动发现，零配置扩展 |
| Audio | A | 对象池优化，配置驱动 |
| UI | B+ | 生命周期完整，封装已优化 |
| EventBus | A | 线程安全，优先级支持 |
| ObjectPool | A | 功能完整，编辑器调试支持 |
| SourceLoad | B+ | 抽象良好，待扩展 Addressables |
| DataManager | A | 职责分离，多存档槽完善 |
| Config | A | ScriptableObject 最佳实践 |

---

## 3. 目录结构

```
Game/PVZ_GAME_ALL/
├── Assets/
│   ├── Art/                          # 美术资源（Textures / UI）
│   ├── Prefabs/core/                 # 核心预制体（GAMEINIT.prefab）
│   ├── Resources/                    # 运行时加载资源
│   │   ├── Audio/BGM/                # 背景音乐 (B_001.mp3, B_002.MP3)
│   │   ├── Configs/                  # GameSettingConfig.asset
│   │   └── Prefabs/UI/              # UI 面板预制体 (MainMenuPanel.prefab)
│   ├── Scenes/                       # 场景 (Test.unity)
│   ├── Scripts/                      # ★ 全部源代码
│   │   ├── Audio/                    # 音频模块 (Audio.asmdef)
│   │   ├── Core/                     # 启动模块 (Core.asmdef)
│   │   ├── Data/Config/              # 配置定义 (Config.asmdef)
│   │   ├── DataManager/              # 数据与存档 (DataManager.asmdef)
│   │   ├── EventSystem/EventBus/     # 事件总线 (EventBus.asmdef)
│   │   ├── GameBase/                 # 基础接口 (GameBase.asmdef)
│   │   ├── ObjectPool/               # 对象池 (ObjectPool.asmdef + Editor)
│   │   ├── SourceLoad/               # 资源加载 (SourceLoad.asmdef)
│   │   ├── Test/                     # 测试与调试脚本
│   │   │   ├── EditMode/             # EditMode 单元测试
│   │   │   └── TestUI.cs             # 运行时调试组件
│   │   ├── UI/                       # UI 模块 (UI.asmdef)
│   │   └── USEDOCX/                  # 模块使用文档与架构报告
│   ├── Settings/                     # URP 渲染设置
│   └── TextMesh Pro/                 # TMP 内置资源
├── Packages/                         # 包清单 (manifest.json)
└── ProjectSettings/                  # Unity 工程设置
```

---

## 4. 程序集与依赖关系

所有代码通过 `.asmdef` 划分为独立程序集。`Assembly-CSharp` 作为兜底程序集，承载未声明 asmdef 的脚本（如 `TestUI.cs`、`MainMenuPanel.cs`）。

### 4.1 程序集依赖表

| 程序集 | 命名空间 | 依赖 | 职责 |
|--------|----------|------|------|
| GameBase | `GameBase` | 无 | 系统接口与单例基类 |
| Config | `Config` | 无 | 游戏配置数据结构 |
| EventBus | `EventBus` | 无 | 事件发布订阅 |
| SourceLoad | `SourceLoad` | 无 | 资源加载抽象 |
| ObjectPool | `ObjectPool` | GameBase | 对象池系统 |
| ObjectPool.Editor | `ObjectPool.Editor` | ObjectPool | 编辑器调试工具（仅 Editor） |
| Core | `Core` | GameBase | 系统初始化与生命周期驱动 |
| DataManager | `DataManager` | GameBase, Config, Unity.Nuget.Newtonsoft.Json | 数据与存档管理 |
| Audio | `Audio` | GameBase, Config, SourceLoad, ObjectPool, DataManager | 音频管理 |
| UI | `UI` | GameBase, Config, SourceLoad, ObjectPool, DataManager | UI 面板管理 |
| Tests.EditMode | `Tests.EditMode` | EventBus, DataManager, ObjectPool, GameBase | EditMode 单元测试（仅 Editor） |

### 4.2 依赖关系图

```
Config          (no deps)
GameBase        (no deps)
EventBus        (no deps)
SourceLoad      (no deps)
ObjectPool      → GameBase
  └── ObjectPool.Editor  → ObjectPool (Editor-only)
Core            → GameBase
DataManager     → GameBase, Config, Newtonsoft.Json
Audio           → GameBase, Config, SourceLoad, ObjectPool, DataManager
UI              → GameBase, Config, SourceLoad, ObjectPool, DataManager
Tests.EditMode  → EventBus, DataManager, ObjectPool, GameBase (Editor-only)
```

> 依赖方向严格自底向上，无循环依赖。`GameBase` 是所有模块的共同根基。

---

## 5. 启动流程

`GameInitializer` 是一个 `DontDestroyOnLoad` 的 `MonoSingleton`，挂在场景的 `GAMEINIT` 预制体上。其 `Awake()` 触发整个框架的启动。

```
Unity 加载场景
       │
       ▼
┌──────────────────────────┐
│ GameInitializer.Awake()  │  ← MonoSingleton 自动创建
└────────┬─────────────────┘
         │  OnSingletonAwake()
         ▼
┌──────────────────────────────────────────┐
│ DiscoverGameSystems()                    │
│ 反射扫描所有程序集中实现 IGameSystem 的    │
│ 非抽象类、非 MonoBehaviour 类             │
└────────┬─────────────────────────────────┘
         │  Activator.CreateInstance 实例化
         ▼
┌──────────────────────────────────────────┐
│ InitializeAllSystems()                   │
│ 按 Priority 升序排序，依次调用 Initialize()│
│ (数字越小越先初始化)                       │
└────────┬─────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ Preload 阶段                              │
│ 对实现 IGameSystemPreload 的系统调用 Preload()│
└────────┬─────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────┐
│ 运行时帧循环                              │
│ Update()  → IGameSystemUpdate.Update()    │
│ LateUpdate() → IGameSystemLateUpdate.LateUpdate()│
└────────┬─────────────────────────────────┘
         │  OnDestroy()
         ▼
┌──────────────────────────────────────────┐
│ ShutdownAllSystems()                     │
│ 按 Priority 降序，逆序调用 Shutdown()      │
└──────────────────────────────────────────┘
```

### 系统初始化顺序（按 Priority 升序）

| 顺序 | 系统 | Priority | 初始化动作 |
|------|------|----------|-----------|
| 1 | DataManager | 50 | 加载 `GameSettingConfig`，初始化配置缓存与运行时数据字典 |
| 2 | SaveManager | 51 | 初始化持久化目录，加载所有存档槽信息 |
| 3 | AudioSystem | 1000 | 创建 `AudioManager` 单例，初始化音频池，播放启动 BGM |
| 4 | BaseUIManager | 2000 | 读取 UI 配置，打开启动面板（默认 `MainMenuPanel`） |

> 关闭时按 Priority 降序逆序执行 `Shutdown()`，保证后初始化的系统先关闭。

---

## 6. 核心模块详解

### 6.1 GameBase 基础层

**程序集**：`GameBase`（无依赖） · **命名空间**：`GameBase`

框架的最底层，定义所有系统接口与单例基类，被几乎所有模块引用。

#### `IGameSystem` 接口族

文件：[IGameSystem.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/GameBase/IGameSystem.cs)

```csharp
public interface IGameSystem
{
    int Priority { get; }   // 越小越先初始化、越后关闭
    void Initialize();
    void Shutdown();
}

// 可选扩展接口（按需实现）
public interface IGameSystemPreload : IGameSystem    { void Preload(); }
public interface IGameSystemUpdate : IGameSystem     { void Update(float deltaTime); }
public interface IGameSystemLateUpdate : IGameSystem { void LateUpdate(float deltaTime); }
```

- `IGameSystem`：系统必须实现的基础接口，定义优先级与初始化/关闭生命周期。
- `IGameSystemPreload`：初始化完成后的预加载阶段（如预热资源）。
- `IGameSystemUpdate` / `IGameSystemLateUpdate`：由 `GameInitializer` 每帧驱动。

#### `MonoSingleton<T>` 单例基类

文件：[MonoSingleton.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/GameBase/MonoSingleton.cs)

提供线程安全的 MonoBehaviour 单例模板：

- `Instance`：双重检查锁 + `FindObjectOfType` 兜底，未找到时自动创建 GameObject。
- `HasInstance`：安全判断实例是否存在（考虑退出状态）。
- `Awake()`：处理重复实例销毁，调用 `DontDestroyOnLoad`，触发 `OnSingletonAwake()`。
- `OnApplicationQuit()` / `OnDestroy()`：设置退出标志，防止退出期间访问已销毁实例。

子类应重写 `OnSingletonAwake()` 完成自定义初始化，重写 `OnDestroy()` 时须调用 `base.OnDestroy()`。

---

### 6.2 Core 启动模块

**程序集**：`Core`（依赖 GameBase） · **命名空间**：`Core`

#### `GameInitializer`

文件：[GameInitializer.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Core/GameInitializer.cs)

框架的启动入口，继承 `MonoSingleton<GameInitializer>`。核心职责：

| 成员 | 说明 |
|------|------|
| `_systems` | 所有已注册的 `IGameSystem` 实例列表 |
| `_updateSystems` / `_lateUpdateSystems` | 实现了帧更新接口的系统子集，避免每帧类型判断 |
| `SystemCount` | 已注册系统数量 |
| `DiscoverGameSystems()` | 反射扫描 `AppDomain` 所有程序集，找出非抽象、非 MonoBehaviour 的 `IGameSystem` 实现类 |
| `RegisterSystem(Type)` | `Activator.CreateInstance` 实例化系统并分类登记 |
| `InitializeAllSystems()` | 按 `Priority` 升序调用 `Initialize()`，再对 `IGameSystemPreload` 调用 `Preload()` |
| `ShutdownAllSystems()` | 按 `Priority` 降序调用 `Shutdown()` 并清空列表 |
| `Update()` / `LateUpdate()` | 每帧驱动 `IGameSystemUpdate` / `IGameSystemLateUpdate` 系统 |
| `AddSystem<T>()` / `RemoveSystem<T>()` | 运行时动态增删系统 |

**关键设计**：反射扫描带 `try-catch` 保护，单个程序集扫描失败或单个系统初始化失败不会阻断整体启动，错误以 `Debug.LogError` 输出。

---

### 6.3 Config 配置模块

**程序集**：`Config`（无依赖） · **命名空间**：`Config`

#### `GameSettingConfig`

文件：[GameSettingConfig.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Data/Config/GameSettingConfig.cs)

`ScriptableObject` 配置资产，通过菜单 `Config/GameSettingConfig` 创建，存储于 `Resources/Configs/GameSettingConfig.asset`。包含四组配置：

| 配置组 | 类型 | 字段 | 默认值 |
|--------|------|------|--------|
| **AudioSettings** `audio` | 音频 | masterVolume / bgmVolume / sfxVolume / startupBGMPath | 1 / 1 / 1 / "Audio/BGM/B_001" |
| **PoolSettings** `pool` | 对象池 | audioInitialPoolSize / audioMaxPoolSize | 10 / 30 |
| **UISettings** `ui` | UI | startupPanelName / enablePanelPool / panelPoolInitialSize | "MainMenuPanel" / true / 3 |
| **DataSettings** `data` | 数据 | enableCache / persistentFolderName / autoSaveInterval | true / "GameData" / 60 |

> **配置访问约定**：所有模块必须通过 `DataManager.Instance.LoadConfig<GameSettingConfig>("Configs/GameSettingConfig")` 获取配置，以利用缓存机制，禁止直接调用 `ResourceManager.Load` 或 `Resources.Load`。

---

### 6.4 EventBus 事件总线

**程序集**：`EventBus`（无依赖） · **命名空间**：`EventBus`

基于观察者模式的静态事件系统，实现模块间解耦通信。

#### `IEvent`

文件：[IEvent.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/EventSystem/EventBus/IEvent.cs)

空标记接口，所有事件结构体实现此接口即可被总线识别。

#### `EventBus`

文件：[EventBus.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/EventSystem/EventBus/EventBus.cs)

静态类，线程安全（`lock` 保护）。核心 API：

| 方法 | 说明 |
|------|------|
| `Subscribe<T>(Action<T> handler, int priority = 0)` | 订阅事件，priority 越大越先被调用（订阅后自动按优先级排序） |
| `Unsubscribe<T>(Action<T> handler)` | 取消订阅 |
| `Publish<T>(T eventData)` | 同步发布事件（在调用线程执行所有处理器，每个处理器独立 try-catch） |
| `PublishAsync<T>(T eventData)` | 异步发布，通过 `ThreadPool.QueueUserWorkItem` 在线程池执行 |
| `Clear()` / `Clear<T>()` | 清空全部或指定事件处理器 |
| `GetHandlerCount<T>()` / `HasHandler<T>()` | 查询处理器数量与是否存在 |

**关键实现细节**：
- `Publish` 在锁内拷贝处理器列表后释放锁再遍历调用，避免回调中修改列表导致的死锁。
- 每个处理器独立 `try-catch`，单个处理器异常不影响其他处理器执行。
- `EventHandler<T>` 包装类实现 `IEventHandler`，承载 `Action<T>` 与优先级。

---

### 6.5 SourceLoad 资源加载

**程序集**：`SourceLoad`（无依赖） · **命名空间**：`SourceLoad`

资源加载的抽象层，采用策略模式隔离具体加载实现。

#### `IResourceLoader`

文件：[IResourceLoader.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/SourceLoad/IResourceLoader.cs)

```csharp
public interface IResourceLoader
{
    T Load<T>(string path) where T : UnityEngine.Object;
    void LoadAsync<T>(string path, Action<T> onComplete) where T : UnityEngine.Object;
    void Unload(UnityEngine.Object asset);
}
```

#### `ResourcesLoader`

文件：[ResourcesLoader.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/SourceLoad/ResourcesLoader.cs)

默认实现，直接委托 `UnityEngine.Resources.Load` / `LoadAsync` / `UnloadAsset`。

#### `ResourceManager`

文件：[ResourceManager.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/SourceLoad/ResourceManager.cs)

静态门面（Facade），封装加载器切换：

- 静态构造函数自动初始化默认 `ResourcesLoader`。
- `SetLoader(IResourceLoader)`：运行时替换加载器（如切换到 Addressables）。
- `Load<T>` / `LoadAsync<T>` / `Unload`：转发到当前加载器，未初始化时输出错误日志。

> **待优化**：当前无资源缓存，每次加载都调用底层 API（见 OPT-005）。

---

### 6.6 ObjectPool 对象池

**程序集**：`ObjectPool`（依赖 GameBase） · **命名空间**：`ObjectPool`

功能完整的对象池系统，支持 GameObject 与泛型 C# 对象，含编辑器调试工具。

#### 核心接口

| 接口 | 文件 | 说明 |
|------|------|------|
| `IPool<T>` | [IPool.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Core/IPool.cs) | 池的基础接口：`Count` / `ActiveCount` / `Capacity` / `Get` / `Release` / `Clear` / `Preload` |
| `IPoolObject` | [IPoolObject.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Core/IPoolObject.cs) | 池化对象生命周期回调：`OnGetFromPool` / `OnReleaseToPool` / `OnDestroyFromPool` |
| `IGameObjectPoolObject` | 同上 | 扩展 `IPoolObject`，增加 `GameObject` / `Transform` 属性 |

#### `PoolConfig`

文件：[PoolConfig.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Core/PoolConfig.cs)

池配置（可序列化）：

| 字段 | 默认 | 说明 |
|------|------|------|
| `initialSize` | 10 | 初始预创建数量 |
| `maxSize` | 100 | 最大容量（0 = 无限） |
| `autoExpand` | true | 池空时是否自动扩容 |
| `autoReleaseOnSceneChange` | true | 场景切换时自动释放 |
| `autoReleaseInterval` | -1 | 自动释放间隔秒（-1 禁用） |
| `collectionCheck` | true | 重复释放检查 |

预设：`Default` / `Small(5,20)` / `Medium(20,100)` / `Large(50,500)` / `Unlimited(10,0)`。

#### `GameObjectPool`

文件：[GameObjectPool.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Pool/GameObjectPool.cs)

基于 `Stack<GameObject>` 的 GameObject 池，实现 `IPool<GameObject>` 与 `IDisposable`：

- **Get**：优先从栈弹出并重置位置/旋转/父级；栈空时按 `autoExpand`/`maxSize` 策略实例化或抛异常；激活对象并触发 `IPoolObject.OnGetFromPool`。
- **Release**：从活动列表移除（可选重复释放检查），触发 `OnReleaseToPool`，禁用并压回栈（超容量则销毁）。
- **Preload**：预实例化对象压入栈。
- **ReleaseAll** / **Clear** / **Dispose**：批量释放与销毁。
- **SetReleaseCallback**：为特定对象注册释放回调。

#### `ObjectPool<T>`

文件：[ObjectPool.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Pool/ObjectPool.cs)

泛型对象池（`T : class`），支持自定义 `createFunc` 与 get/release/destroy 回调。可选 `HashSet<T>` 做重复释放检查。提供 `GetHandle()` 返回 `PoolHandle<T>`（IDisposable 句柄，支持 `using` 语法自动释放）。

#### `ListPool<T>` / `DictionaryPool<TKey, TValue>`

文件：[ListPool.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Pool/ListPool.cs) · [DictionaryPool.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Pool/DictionaryPool.cs)

静态泛型池，复用 `List<T>` / `Dictionary`，线程安全（`lock`）。提供 `Get` / `Release` / `Clear` / `WarmUp` 与 `GetHandle()`（返回对应的 `ListPoolHandle<T>` / `DictionaryPoolHandle`）。

#### `PoolHandle<T>` 句柄族

文件：[PoolHandle.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Core/PoolHandle.cs)

`IDisposable` 句柄结构体，`Dispose()` 自动归还对象到池。支持 `implicit operator bool` 判断有效性。包含 `PoolHandle<T>` / `ListPoolHandle<T>` / `DictionaryPoolHandle<TKey,TValue>`。

#### `ObjectPoolManager`

文件：[ObjectPoolManager.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Manager/ObjectPoolManager.cs)

`MonoSingleton<ObjectPoolManager>`，统一管理所有命名池：

- `GetOrCreatePool(key, prefab, config)`：创建/获取 GameObjectPool，按 `initialSize` 预加载。
- `GetOrCreatePool<T>(key, ...)`：创建/获取泛型 `ObjectPool<T>`。
- `Spawn` / `Despawn`：快捷生成/回收。
- `OnSceneLoaded`：监听场景加载，按配置自动释放标记 `autoReleaseOnSceneChange` 的池。
- `GetAllPoolInfo()`：返回所有池的 `PoolInfo`（键/数量/活动数/容量/类型），供调试窗口使用。

#### 扩展与事件

| 文件 | 说明 |
|------|------|
| [PoolExtensions.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Extension/PoolExtensions.cs) | `GameObject` 扩展方法：`GetFromPool` / `ReleaseToPool` / `ReleaseToPoolDelayed` / `CreatePool`；`PoolHelper` 提供按秒/按帧延迟释放；内部 `CoroutineRunner` 单例驱动协程 |
| [PoolEvents.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Scripts/Extension/PoolEvents.cs) | 静态事件钩子：`OnPoolCreated` / `OnPoolRemoved` / `OnAllPoolsCleared` / `OnObjectGet` / `OnObjectRelease`，供编辑器调试窗口订阅 |

#### 编辑器工具（ObjectPool.Editor）

| 文件 | 说明 |
|------|------|
| [PoolDebuggerWindow.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Editor/PoolDebuggerWindow.cs) | 菜单 `Tools/ObjectPool/调试窗口`：池列表（缓存/使用中/容量）、性能统计（获取/释放/创建次数/命中率）、设置（自动刷新/预热）。订阅 `PoolEvents` 实时统计 |
| [ObjectPoolEditor.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/ObjectPool/Editor/ObjectPoolEditor.cs) | `PoolConfig` 的 `PropertyDrawer` 与 `CustomEditor`，提供中文字段标签与预设按钮（小型/中型/大型/无限制） |

---

### 6.7 DataManager 数据管理

**程序集**：`DataManager`（依赖 GameBase, Config, Newtonsoft.Json） · **命名空间**：`DataManager`

数据与存档的统一管理中心，配置加载与存档管理职责分离。

#### `DataManager`

文件：[DataManager.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/DataManager/DataManager.cs)

`IGameSystem`（Priority 50），线程安全单例（`lock`）。两大职责：

**① 配置加载与缓存**

| 方法 | 说明 |
|------|------|
| `LoadConfig<T>(string path)` | 从 Resources 加载 ScriptableObject 配置；`enableCache` 开启时缓存于 `_configCache`，重复加载直接命中缓存 |
| `ClearConfigCache()` | 清空配置缓存 |

> 配置路径不带 `Resources/` 前缀与 `.asset` 后缀，如 `"Configs/GameSettingConfig"`。

**② 运行时数据管理**

| 方法 | 说明 |
|------|------|
| `Register<T>(key, data)` | 注册/覆盖运行时键值数据 |
| `Get<T>(key)` / `TryGet<T>(key, out data)` | 获取运行时数据 |
| `Unregister(key)` / `Contains(key)` | 移除/判断存在 |
| `ClearRuntimeData()` | 清空运行时数据 |

> 关卡临时数据可通过 `Register("LevelData", ...)` 注册，退出关卡时 `Unregister`。

#### `SaveManager`

文件：[SaveManager.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/DataManager/SaveManager.cs)

`IGameSystem` + `IGameSystemUpdate`（Priority 51），线程安全单例。多存档槽（默认 3 槽）存档系统：

| 成员 | 说明 |
|------|------|
| `MaxSaveSlots` | 最大存档槽数（3） |
| `CurrentSlotIndex` / `HasValidSave` | 当前槽索引与有效性 |
| `HasUnsavedChanges` | 是否有未保存变更 |
| `OnAutoSaveRequested` | 自动保存事件（`Action<int>`），业务方订阅后由其负责实际保存数据 |
| `SelectSlot(slotIndex)` | 选择当前存档槽 |
| `LoadSaveData<T>(slotIndex)` | 加载指定槽的存档（文件不存在则返回 `new T()`） |
| `SaveSaveData<T>(slotIndex, data)` | 保存到指定槽，自动写入 `lastSaveTime` 与槽信息 |
| `GetCurrentSaveData<T>()` / `SaveCurrentData<T>(data)` | 操作当前槽的便捷方法 |
| `MarkDirty()` | 标记有未保存变更，触发自动保存计时 |
| `AutoSave()` | 触发自动保存事件 |
| `DeleteSlot(slotIndex)` | 删除存档槽目录与信息 |
| `GetAllSaveSlotInfos()` / `GetSaveSlotInfo(slotIndex)` | 获取存档槽信息列表 |
| `Update(deltaTime)` | 自动保存计时：累计到 `autoSaveInterval` 触发 `AutoSave()` |

**存档目录结构**：`Application.persistentDataPath/{persistentFolderName}/`
```
GameData/
├── Slot_0/
│   └── {DataName}.json
├── Slot_0_info.json
├── Slot_1/...
└── Slot_2/...
```

#### `ISaveData` / `SaveSlotInfo` / `GameSaveData`

- `ISaveData`：存档数据接口，要求实现 `lastSaveTime`（string）与 `playTime`（float）。
- `SaveSlotInfo`：存档槽元信息（槽号/是否空/最后保存时间/游戏时长）。
- `GameSaveData`：当前游戏存档数据实现（字段待补充 TODO）。

#### `SerializationUtility`

文件：[SerializationUtility.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/DataManager/SerializationUtility.cs)

Newtonsoft.Json 静态封装：

| 方法 | 说明 |
|------|------|
| `Serialize<T>(data)` | 序列化为 JSON 字符串（`Formatting.Indented`） |
| `Deserialize<T>(json)` | 反序列化 |
| `SaveToFile<T>(data, path)` | 序列化并写入文件（自动创建目录） |
| `LoadFromFile<T>(path)` | 从文件读取并反序列化 |
| `FileExists(path)` / `DeleteFile(path)` / `DeleteDirectory(path)` | 文件操作 |

所有方法带 `try-catch`，失败返回 `null`/`default`/`false` 并输出错误日志。

---

### 6.8 Audio 音频模块

**程序集**：`Audio`（依赖 GameBase, Config, SourceLoad, ObjectPool, DataManager） · **命名空间**：`Audio`

#### `AudioSystem`

文件：[AudioSystem.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Audio/AudioSystem.cs)

`IGameSystem`（Priority 1000），作为 `AudioManager` 的系统包装器：

- `Initialize()`：触发 `AudioManager.Instance` 创建并调用其 `Initialize()`。
- `Shutdown()`：调用 `AudioManager.Instance.Shutdown()`。

#### `AudioManager`

文件：[AudioManager.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Audio/AudioManager.cs)

`MonoSingleton<AudioManager>`，BGM 与 SFX 分离管理：

**BGM（背景音乐）**
- 单一专用 `AudioSource`（`OnSingletonAwake` 时创建，`loop=true`）。
- `PlayBGM(clip, config)` / `StopBGM()` / `PauseBGM()` / `ResumeBGM()` / `IsBGMPlaying`。

**SFX（音效）**
- 通过 `GameObjectPool` 复用 `PooledAudioSource`（池键 `"AudioSourcePool"`）。
- `PlaySFX(clip, config)` / `PlaySFXAtPosition(clip, position, config)` / `StopSFX(source)` / `StopAllSFX()`。
- `Update()` 每帧扫描 `_activeSources`，回收播放完毕的音源到池。

**音量控制**
- `MasterVolume` / `BGMVolume` / `SFXVolume`（0~1，`Mathf.Clamp01`）。
- `SetVolumeSettings(master, bgm, sfx)`：批量设置。
- 实际音量 = `master × 分通道 × SoundConfig.volume`。

**生命周期**
- `Initialize()`：从 `DataManager` 加载配置，应用音量、创建池配置、播放启动 BGM。
- `Shutdown()`：停止全部并清理池。
- `PauseAll()` / `ResumeAll()` / `StopAll()`：全局控制。

#### `PooledAudioSource`

文件：[PooledAudioSource.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Audio/PooledAudioSource.cs)

实现 `IGameObjectPoolObject` 的池化音源组件：

- `OnGetFromPool()`：激活 GameObject，重置 `playOnAwake`/`loop`。
- `OnReleaseToPool()`：停止播放、清空 clip、禁用 GameObject。
- `OnDestroyFromPool()`：销毁 GameObject。
- `Play(clip, volume, pitch, loop, spatialBlend, priority)`：一次性配置并播放。

#### `SoundConfig`

文件：[SoundConfig.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Audio/SoundConfig.cs)

可序列化音效参数（volume / pitch / loop / spatialBlend / priority）。预设：
- `SoundConfig.BGM`：volume=1, pitch=1, loop=true
- `SoundConfig.SFX`：volume=1, pitch=1, loop=false
- `SoundConfig.Default`：全默认值

---

### 6.9 UI 界面模块

**程序集**：`UI`（依赖 GameBase, Config, SourceLoad, ObjectPool, DataManager） · **命名空间**：`UI`

#### `BasePanel`

文件：[BasePanel.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/UI/BasePanel.cs)

抽象面板基类（MonoBehaviour），实现完整生命周期状态机：

```
None → Opening → Opened → (Paused ↔ Resumed) → Closing → Closed
```

| 状态 | 触发 |
|------|------|
| `Opening` | `OpenPanel()` 调用 |
| `Opened` | `OnBeforeOpen()` + `OnOpened()` 执行后 |
| `Paused` | `OnDisable()`（如 `SetActive(false)`） |
| `Resumed` | `OnEnable()`（从 Paused 恢复） |
| `Closing` / `Closed` | `ClosePanel()` 调用，完成后销毁 GameObject |

子类须实现 `UIName`（面板唯一标识）与 `InitUI()`（在 `Awake` 调用），可重写虚方法 `OnBeforeOpen` / `OnOpened` / `OnPause` / `OnResume` / `OnBeforeClose`。

#### `BaseUIManager`

文件：[BaseUIManager.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/UI/BaseUIManager.cs)

`IGameSystem`（Priority 2000），普通单例（非 MonoSingleton）。面板的打开/关闭/池化管理中心：

**核心字段**
- `_panelDict`：已打开面板字典（已封装为 `IReadOnlyDictionary` 公开访问 `PanelDict`）。
- `_panelPool`：面板对象池（`Queue<BasePanel>`，按面板名分组）。
- `_prefabDict`：面板预制体缓存。
- `_customPathDict`：自定义加载路径注册表。
- `_sortingOrder`：自增排序层级，保证后开面板在上。

**主要方法**

| 方法 | 说明 |
|------|------|
| `Initialize()` | 从 DataManager 读取 UI 配置，打开 `startupPanelName` 面板 |
| `OpenPanel(panelName)` | 打开面板：已打开则激活；池中有则复用；否则加载预制体实例化。自动分配 sortingOrder |
| `ClosePanel(panelName)` | 关闭面板：启用池时归还池，否则销毁 |
| `CloseAllPanel()` | 关闭所有已打开面板 |
| `PreloadPanel(panelName)` | 预实例化 `_initialPoolSize` 个面板入池 |
| `RegisterCustomPath(panelName, path)` | 注册非默认路径的面板 |
| `IsPanelOpened(name)` / `GetPanel(name)` | 查询 |
| `ClearPool()` | 清空面板池并销毁池根节点 |
| `Shutdown()` | 关闭所有面板、清空池、销毁池根 |

**面板加载约定**：默认从 `Resources/Prefabs/UI/{panelName}` 加载，可通过 `RegisterCustomPath` 覆盖。

#### `MainMenuPanel`

文件：[MainMenuPanel.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/UI/MainMenuPanel.cs)

主菜单面板实现（`UIName = "MainMenuPanel"`），`InitUI()` 当前为空，作为启动面板占位。

---

## 7. 关键类与函数索引

### 7.1 类索引

| 类 | 模块 | 基类/接口 | 职责 |
|----|------|-----------|------|
| `IGameSystem` | GameBase | interface | 系统基础接口 |
| `MonoSingleton<T>` | GameBase | MonoBehaviour | 线程安全单例基类 |
| `GameInitializer` | Core | MonoSingleton | 反射发现并驱动所有系统 |
| `GameSettingConfig` | Config | ScriptableObject | 全局配置资产 |
| `EventBus` | EventBus | static class | 事件发布订阅中心 |
| `ResourceManager` | SourceLoad | static class | 资源加载门面 |
| `ResourcesLoader` | SourceLoad | IResourceLoader | Resources 默认加载器 |
| `ObjectPoolManager` | ObjectPool | MonoSingleton | 池统一管理 |
| `GameObjectPool` | ObjectPool | IPool<GameObject> | GameObject 池 |
| `ObjectPool<T>` | ObjectPool | IPool<T> | 泛型对象池 |
| `ListPool<T>` / `DictionaryPool` | ObjectPool | static | 集合池 |
| `DataManager` | DataManager | IGameSystem | 配置缓存与运行时数据 |
| `SaveManager` | DataManager | IGameSystem, IGameSystemUpdate | 多槽存档管理 |
| `SerializationUtility` | DataManager | static | JSON 序列化工具 |
| `AudioSystem` | Audio | IGameSystem | 音频系统包装器 |
| `AudioManager` | Audio | MonoSingleton | BGM/SFX 管理 |
| `PooledAudioSource` | Audio | IGameObjectPoolObject | 池化音源 |
| `BaseUIManager` | UI | IGameSystem | 面板生命周期管理 |
| `BasePanel` | UI | MonoBehaviour | 面板基类（状态机） |

### 7.2 关键函数索引

| 函数 | 位置 | 说明 |
|------|------|------|
| `GameInitializer.DiscoverGameSystems()` | Core | 反射扫描所有 IGameSystem 实现 |
| `GameInitializer.InitializeAllSystems()` | Core | 按 Priority 排序初始化 + Preload |
| `EventBus.Publish<T>()` | EventBus | 同步发布事件（拷贝处理器列表后调用） |
| `EventBus.PublishAsync<T>()` | EventBus | 线程池异步发布 |
| `ResourceManager.Load<T>()` | SourceLoad | 加载资源（转发到当前 loader） |
| `ObjectPoolManager.GetOrCreatePool()` | ObjectPool | 创建/获取命名池 |
| `GameObjectPool.Get()` | ObjectPool | 获取对象（栈弹出或实例化） |
| `GameObjectPool.Release()` | ObjectPool | 归还对象（回调+压栈/销毁） |
| `DataManager.LoadConfig<T>()` | DataManager | 加载并缓存 ScriptableObject 配置 |
| `SaveManager.SaveSaveData<T>()` | DataManager | 保存存档到指定槽 |
| `SaveManager.Update()` | DataManager | 自动保存计时驱动 |
| `SerializationUtility.SaveToFile<T>()` | DataManager | JSON 序列化写文件 |
| `AudioManager.PlayBGM()` / `PlaySFX()` | Audio | 播放 BGM/SFX |
| `BaseUIManager.OpenPanel()` | UI | 打开面板（池复用/实例化） |
| `BasePanel.OpenPanel()` / `ClosePanel()` | UI | 面板状态机驱动 |

---

## 8. 设计模式总览

| 模式 | 应用位置 | 说明 |
|------|----------|------|
| 单例模式 | `MonoSingleton<T>`、`DataManager`、`SaveManager`、`BaseUIManager` | 全局唯一访问点 |
| 反射自动发现 | `GameInitializer` | 零配置注册系统 |
| 策略模式 | `IResourceLoader` / `ResourceManager` | 可替换资源加载策略 |
| 门面模式 | `ResourceManager` | 简化资源加载调用 |
| 观察者模式 | `EventBus` / `PoolEvents` | 事件驱动解耦通信 |
| 对象池模式 | `ObjectPool` 全家族 | 复用对象减少 GC |
| 接口隔离 | `IGameSystem` 接口族 | 按需实现生命周期方法 |
| 包装器模式 | `AudioSystem` 包装 `AudioManager` | 系统接口适配 |
| 状态机模式 | `BasePanel` 生命周期 | 面板状态流转 |
| 工厂方法 | `ObjectPool<T>` 的 `createFunc` | 自定义对象创建 |

---

## 9. 项目运行方式

### 9.1 环境要求

- **Unity Editor**：2022.3.42f1c1（见 `ProjectSettings/ProjectVersion.txt`）
- **渲染管线**：URP 14.0.11
- **必装包**（见 `Packages/manifest.json`）：
  - `com.unity.render-pipelines.universal` 14.0.11
  - `com.unity.nuget.newtonsoft-json` 3.2.2
  - `com.unity.textmeshpro` 3.0.6
  - `com.unity.test-framework` 1.1.33
  - `com.unity.feature.2d` 2.0.1

### 9.2 打开与运行

1. 用 Unity Hub 打开 `Game/PVZ_GAME_ALL/` 目录（选择 2022.3.42f1c1 版本）。
2. 等待 Unity 完成包导入与编译。
3. 打开场景 `Assets/Scenes/Test.unity`。
4. 场景中需包含 `GAMEINIT` 预制体（`Assets/Prefabs/core/GAMEINIT.prefab`），其挂载 `GameInitializer` 组件触发框架启动。
5. 点击 ▶ Play 进入运行模式：
   - `GameInitializer.Awake()` 自动发现并初始化所有系统。
   - `DataManager` → `SaveManager` → `AudioSystem`（播放启动 BGM `Audio/BGM/B_001`）→ `BaseUIManager`（打开 `MainMenuPanel`）。

> 项目未配置 CLI 构建流水线，需通过 Unity Editor 或 IDE 打开 `PVZ_GAME_ALL.sln`。

### 9.3 调试

- **TestUI 组件**：挂载 `TestUI.cs` 的 GameObject 提供 ContextMenu 测试项（打开主面板、播放/停止 BGM、播放 SFX、调节音量）。
- **对象池调试窗口**：菜单 `Tools/ObjectPool/调试窗口`，运行时查看池状态与性能统计。

---

## 10. 测试

### 10.1 测试程序集

`Tests.EditMode`（`Assets/Scripts/Test/EditMode/Tests.EditMode.asmdef`），仅 Editor 平台，引用 EventBus / DataManager / ObjectPool / GameBase。

### 10.2 测试用例

| 文件 | 覆盖内容 |
|------|----------|
| [EventBusTests.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Test/EditMode/EventBusTests.cs) | 订阅发布、无订阅者不抛异常、取消订阅、多订阅者、优先级顺序、事件类型隔离、HasHandler、Clear |
| [ObjectPoolTests.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Test/EditMode/ObjectPoolTests.cs) | 预加载创建对象、Get 返回激活对象、Release 归还、ReleaseAll、容量限制（autoExpand=false 抛异常） |
| [SerializationUtilityTests.cs](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/Test/EditMode/SerializationUtilityTests.cs) | 序列化 JSON、null 处理、反序列化、空串处理、文件读写往返、FileExists、DeleteFile |

### 10.3 运行测试

Unity Editor → `Window` → `General` → `Test Runner` → `EditMode` → `Run All`。

---

## 11. 扩展指南

### 11.1 添加新游戏系统

1. 在模块目录创建 `.asmdef` 并声明 `references`。
2. 实现 `IGameSystem`（按需实现 `IGameSystemPreload` / `IGameSystemUpdate` / `IGameSystemLateUpdate`）。
3. 设置合适的 `Priority`（参考现有优先级：数据 50、存档 51、音频 1000、UI 2000）。
4. `GameInitializer` 会自动发现并初始化，无需手动注册。

```csharp
using GameBase;

public class MyNewSystem : IGameSystem
{
    public int Priority => 1500;

    public void Initialize()
    {
        // 初始化逻辑
    }

    public void Shutdown()
    {
        // 清理逻辑
    }
}
```

> 注意：系统类必须是**非 MonoBehaviour**的普通类（`GameInitializer` 反射时排除了 MonoBehaviour），需要 MonoBehaviour 行为的系统应通过包装器（如 `AudioSystem` 包装 `AudioManager`）实现。

### 11.2 添加新配置

1. 在 `GameSettingConfig.cs` 中新增配置类与字段。
2. 在 Unity 中更新 `Resources/Configs/GameSettingConfig.asset`。
3. 通过 `DataManager.Instance.LoadConfig<GameSettingConfig>("Configs/GameSettingConfig")` 读取。

### 11.3 添加新 UI 面板

1. 创建继承 `BasePanel` 的脚本，实现 `UIName` 与 `InitUI()`，按需重写生命周期方法。
2. 制作预制体放到 `Resources/Prefabs/UI/{UIName}.prefab`。
3. 通过 `BaseUIManager.Instance.OpenPanel("{UIName}")` 打开。

### 11.4 添加新事件

```csharp
using EventBus;

public struct MyEvent : IEvent
{
    public int Value;
}

// 订阅
EventBus.EventBus.Subscribe<MyEvent>(e => Debug.Log(e.Value));

// 发布
EventBus.EventBus.Publish(new MyEvent { Value = 42 });
```

---

## 12. 已知优化项

> 详见 [框架优化与问题追踪.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/框架优化与问题追踪.md)

| 编号 | 模块 | 问题 | 状态 |
|------|------|------|------|
| OPT-001 | UI | `_panelDict` 封装为 private + 只读访问器 | ✅ 已解决 |
| OPT-002 | SourceLoad | 仅支持 Resources，待实现 Addressables | ⏳ 待处理 |
| OPT-003 | DataManager | 存档无版本管理，待加迁移机制 | ⏳ 待处理 |
| OPT-004 | UI | 无分层 UI 管理（背景/普通/弹窗/顶层） | ⏳ 待处理 |
| OPT-005 | SourceLoad | 无资源缓存，重复加载浪费 | ⏳ 待处理 |
| OPT-006 | UI | 无面板栈管理，不支持返回 | ⏳ 待处理 |
| OPT-007 | Core | 系统初始化仅靠 Priority，待加依赖声明 | ⏳ 待处理 |
| OPT-008 | Audio | 无音频分组管理 | ⏳ 待处理 |
| OPT-009 | EventBus | 无事件调试工具 | ⏳ 待处理 |
| OPT-010 | ObjectPool | 预热无进度回调 | ⏳ 待处理 |
| OPT-011 | Config | 无配置验证机制 | ⏳ 待处理 |

---

## 附录：相关文档索引

| 文档 | 说明 |
|------|------|
| [CLAUDE.md](file:///workspace/Game/PVZ_GAME_ALL/CLAUDE.md) | 项目开发指引（架构、启动、约定） |
| [架构分析报告.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/架构分析报告.md) | 各模块评级与优化建议 |
| [框架优化与问题追踪.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/框架优化与问题追踪.md) | 优化计划与问题记录 |
| [01-Core模块使用指南.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/01-Core模块使用指南.md) | 系统初始化与生命周期 |
| [02-Audio模块使用指南.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/02-Audio模块使用指南.md) | 音频播放与管理 |
| [03-EventBus模块使用指南.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/03-EventBus模块使用指南.md) | 事件发布订阅 |
| [04-ObjectPool模块使用指南.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/04-ObjectPool模块使用指南.md) | 对象池使用 |
| [05-SourceLoad模块使用指南.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/05-SourceLoad模块使用指南.md) | 资源加载 |
| [06-UI模块使用指南.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/06-UI模块使用指南.md) | UI 面板管理 |
| [07-DataManager模块使用指南.md](file:///workspace/Game/PVZ_GAME_ALL/Assets/Scripts/USEDOCX/07-DataManager模块使用指南.md) | 数据与存档管理 |
