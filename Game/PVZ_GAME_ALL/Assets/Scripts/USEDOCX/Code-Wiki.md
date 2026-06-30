# PVZ_GAME_ALL Code Wiki

> 本文档为 Plants vs Zombies（PVZ）整合版游戏框架的结构化代码百科（Code Wiki），涵盖项目整体架构、主要模块职责、关键类与函数说明、依赖关系以及项目运行方式等关键信息。

---

## 目录

1. [项目概览](#1-项目概览)
2. [技术栈与依赖](#2-技术栈与依赖)
3. [项目目录结构](#3-项目目录结构)
4. [整体架构](#4-整体架构)
5. [模块职责详解](#5-模块职责详解)
6. [关键类与函数说明](#6-关键类与函数说明)
7. [启动流程与生命周期](#7-启动流程与生命周期)
8. [设计模式应用](#8-设计模式应用)
9. [项目运行方式](#9-项目运行方式)
10. [扩展指南](#10-扩展指南)
11. [测试](#11-测试)
12. [已知优化项](#12-已知优化项)

---

## 1. 项目概览

| 属性 | 说明 |
|------|------|
| 项目名称 | PVZ_ALL（植物大战僵尸整合版） |
| 项目类型 | Unity 2D 游戏框架 |
| 引擎版本 | Unity 2022.3.42f1c1 |
| 渲染管线 | URP 14.0.11（Universal Render Pipeline） |
| 序列化库 | Newtonsoft.Json (com.unity.nuget.newtonsoft-json 3.2.2) |
| 架构风格 | 模块化、接口驱动、程序集（asmdef）隔离 |
| 总体评级 | A 级（优秀） |

项目以模块化的程序集为基础，所有代码位于 [Assets/Scripts/](../../Scripts/) 下，按职责拆分为 9 个独立 C# 程序集。系统启动由 `GameInitializer` 通过反射自动发现并按优先级初始化所有 `IGameSystem` 实现，新增系统无需手动注册。

---

## 2. 技术栈与依赖

### 2.1 Unity 包依赖（[Packages/manifest.json](../../../Packages/manifest.json)）

| 包名 | 版本 | 用途 |
|------|------|------|
| com.unity.render-pipelines.universal | 14.0.11 | URP 渲染管线 |
| com.unity.nuget.newtonsoft-json | 3.2.2 | JSON 序列化（存档系统） |
| com.unity.test-framework | 1.1.33 | 单元测试框架 |
| com.unity.textmeshpro | 3.0.6 | 文本渲染 |
| com.unity.timeline | 1.7.6 | 时间线 |
| com.unity.ugui | 1.0.0 | UI 系统 |
| com.unity.feature.2d | 2.0.1 | 2D 工具集（动画/精灵/瓦片等） |
| com.unity.ide.visualstudio | 2.0.22 | VS 集成 |
| com.unity.ide.rider | 3.0.31 | Rider 集成 |
| com.unity.collab-proxy | 2.10.2 | 版本控制代理 |

### 2.2 程序集内部依赖图

```
Config          (无依赖)
GameBase        (无依赖)
EventBus        (无依赖)
SourceLoad      (无依赖)
ObjectPool      → GameBase
  └── ObjectPool.Editor → ObjectPool (仅编辑器)
Core            → GameBase
DataManager     → GameBase, Config, Unity.Nuget.Newtonsoft.Json
Audio           → GameBase, Config, SourceLoad, ObjectPool, DataManager
UI              → GameBase, Config, SourceLoad, ObjectPool, DataManager
```

> 说明：`Assembly-CSharp`（默认程序集）作为无 asmdef 脚本的兜底，例如 `TestUI.cs`、`MainMenuPanel.cs`。

---

## 3. 项目目录结构

```
PVZ_GAME_ALL/
├── Assets/
│   ├── Art/                       # 美术资源（纹理、UI 图集）
│   ├── Prefabs/core/              # 核心 Prefab（GAMEINIT）
│   ├── Resources/
│   │   ├── Audio/
│   │   │   ├── BGM/               # 背景音乐 (B_001.mp3, B_002.MP3)
│   │   │   └── SFX/               # 音效
│   │   ├── Configs/
│   │   │   └── GameSettingConfig.asset   # 全局配置 ScriptableObject
│   │   └── Prefabs/UI/
│   │       └── MainMenuPanel.prefab      # 主菜单面板
│   ├── Scenes/
│   │   └── Test.unity             # 测试场景
│   ├── Scripts/                   # ★ 核心代码目录
│   │   ├── Audio/                 # 音频模块
│   │   ├── Core/                  # 系统初始化模块
│   │   ├── Data/Config/           # 配置定义模块
│   │   ├── DataManager/           # 数据与存档模块
│   │   ├── EventSystem/EventBus/  # 事件总线模块
│   │   ├── GameBase/              # 基础接口与单例
│   │   ├── ObjectPool/            # 对象池模块（含编辑器扩展）
│   │   ├── SourceLoad/            # 资源加载模块
│   │   ├── Test/EditMode/         # EditMode 单元测试
│   │   ├── UI/                    # UI 框架模块
│   │   └── USEDOCX/               # 模块使用文档与本文档
│   ├── Settings/                  # URP 渲染设置
│   └── TextMesh Pro/              # TMP 资源
├── Packages/
│   ├── manifest.json              # 包清单
│   └── packages-lock.json         # 包锁定
├── ProjectSettings/               # Unity 项目设置
├── CLAUDE.md                      # Claude Code 指南
└── README.md
```

---

## 4. 整体架构

### 4.1 分层架构图

```
┌─────────────────────────────────────────────────────────────┐
│                    GameBase (基础层)                          │
│              IGameSystem 接口 / MonoSingleton<T>              │
│                    (无外部依赖，最底层)                         │
└──────────────────────────┬──────────────────────────────────┘
                           │
        ┌──────────────────┼──────────────────┬─────────────────┐
        ▼                  ▼                  ▼                 ▼
   ┌─────────┐      ┌────────────┐     ┌────────────┐    ┌──────────┐
   │ Config  │      │ SourceLoad │     │ ObjectPool │    │ EventBus │
   │ 配置层   │      │  资源层    │     │  池化层    │    │  事件层  │
   └────┬────┘      └─────┬──────┘     └─────┬──────┘    └──────────┘
        │                 │                  │
        └─────────────────┼──────────────────┘
                          │
         ┌────────────────┴────────────────┬────────────────┐
         ▼                                 ▼                ▼
   ┌──────────────┐               ┌──────────────┐  ┌──────────────┐
   │    Audio     │               │      UI      │  │ DataManager  │
   │  音频系统    │               │   UI 系统    │  │  数据管理    │
   └──────┬───────┘               └──────┬───────┘  └──────┬───────┘
          │                              │                 │
          └──────────────┬───────────────┴─────────────────┘
                         ▼
              ┌─────────────────────┐
              │        Core         │
              │   (初始化系统)       │
              │   GameInitializer   │
              │   反射自动发现系统    │
              └─────────────────────┘
```

### 4.2 核心设计原则

- **接口驱动**：所有游戏系统实现 `IGameSystem` 接口，统一生命周期管理。
- **零配置扩展**：新增系统只需实现接口并定义 Priority，`GameInitializer` 反射自动发现，无需手动注册。
- **程序集隔离**：每个模块独立 asmdef，依赖关系显式声明，编译边界清晰。
- **单一职责**：配置加载、资源加载、对象池、事件、UI、音频、存档各自独立。
- **配置驱动**：核心参数集中于 `GameSettingConfig` ScriptableObject。

---

## 5. 模块职责详解

### 5.1 GameBase（基础层）

- **职责**：定义游戏系统接口与 MonoBehaviour 单例基类，是所有模块的基础依赖。
- **关键内容**：
  - `IGameSystem` 及其扩展接口（`IGameSystemPreload`/`IGameSystemUpdate`/`IGameSystemLateUpdate`）
  - `MonoSingleton<T>` 线程安全单例基类
- **依赖**：无
- **文件**：[IGameSystem.cs](../GameBase/IGameSystem.cs)、[MonoSingleton.cs](../GameBase/MonoSingleton.cs)

### 5.2 Config（配置层）

- **职责**：定义全局游戏配置 `GameSettingConfig`（ScriptableObject），集中管理音频/对象池/UI/数据四类设置。
- **依赖**：无
- **文件**：[GameSettingConfig.cs](../Data/Config/GameSettingConfig.cs)
- **配置资产位置**：[Resources/Configs/GameSettingConfig.asset](../../Resources/Configs/GameSettingConfig.asset)

### 5.3 EventBus（事件层）

- **职责**：提供静态、线程安全的发布/订阅事件总线，实现模块间解耦通信。
- **依赖**：无
- **文件**：[EventBus.cs](../EventSystem/EventBus/EventBus.cs)、[IEvent.cs](../EventSystem/EventBus/IEvent.cs)

### 5.4 SourceLoad（资源层）

- **职责**：抽象资源加载接口 `IResourceLoader`，默认实现 `ResourcesLoader`（封装 `UnityEngine.Resources`）。静态门面 `ResourceManager` 统一对外，支持通过 `SetLoader` 切换加载策略（如 Addressables）。
- **依赖**：无
- **文件**：[ResourceManager.cs](../SourceLoad/ResourceManager.cs)、[ResourcesLoader.cs](../SourceLoad/ResourcesLoader.cs)、[IResourceLoader.cs](../SourceLoad/IResourceLoader.cs)

### 5.5 ObjectPool（对象池层）

- **职责**：提供通用对象池系统，支持 GameObject 池与泛型 C# 对象池，含 List/Dictionary 静态池、生命周期回调、编辑器调试窗口。
- **依赖**：GameBase
- **文件**：[ObjectPoolManager.cs](../ObjectPool/Scripts/Manager/ObjectPoolManager.cs)、[GameObjectPool.cs](../ObjectPool/Scripts/Pool/GameObjectPool.cs)、[ObjectPool.cs](../ObjectPool/Scripts/Pool/ObjectPool.cs) 等

### 5.6 DataManager（数据与存档层）

- **职责**：
  - `DataManager`：加载与缓存 ScriptableObject 配置，管理运行时键值数据。
  - `SaveManager`：多存档槽（3 槽）存档管理，支持自动保存。
  - `SerializationUtility`：Newtonsoft.Json 封装，负责序列化与文件读写。
- **依赖**：GameBase, Config, Unity.Nuget.Newtonsoft.Json
- **文件**：[DataManager.cs](../DataManager/DataManager.cs)、[SaveManager.cs](../DataManager/SaveManager.cs)、[SerializationUtility.cs](../DataManager/SerializationUtility.cs)、[GameSaveData.cs](../DataManager/GameSaveData.cs)

### 5.7 Audio（音频系统）

- **职责**：BGM 与 SFX 分离管理。BGM 使用专用 AudioSource，SFX 使用 `PooledAudioSource` 对象池。`AudioSystem` 作为 `IGameSystem` 包装器驱动 `AudioManager`（MonoSingleton）。
- **依赖**：GameBase, Config, SourceLoad, ObjectPool, DataManager
- **文件**：[AudioManager.cs](../Audio/AudioManager.cs)、[AudioSystem.cs](../Audio/AudioSystem.cs)、[PooledAudioSource.cs](../Audio/PooledAudioSource.cs)、[SoundConfig.cs](../Audio/SoundConfig.cs)

### 5.8 UI（UI 系统）

- **职责**：面板生命周期管理（状态机：None→Opening→Opened→Paused→Resumed→Closing→Closed），支持面板对象池、自定义路径注册、SortingOrder 自动分配。
- **依赖**：GameBase, Config, SourceLoad, ObjectPool, DataManager
- **文件**：[BaseUIManager.cs](../UI/BaseUIManager.cs)、[BasePanel.cs](../UI/BasePanel.cs)、[MainMenuPanel.cs](../UI/MainMenuPanel.cs)

### 5.9 Core（初始化层）

- **职责**：`GameInitializer` 作为 `DontDestroyOnLoad` 单例，在 `Awake` 阶段反射扫描所有程序集，发现实现 `IGameSystem` 的非 MonoBehaviour 类，按 `Priority` 升序初始化，并在每帧驱动 `Update`/`LateUpdate` 系统，退出时按逆序 Shutdown。
- **依赖**：GameBase
- **文件**：[GameInitializer.cs](../Core/GameInitializer.cs)

---

## 6. 关键类与函数说明

### 6.1 GameBase 模块

#### `IGameSystem`（接口）[代码](../GameBase/IGameSystem.cs#L3-L8)

```csharp
public interface IGameSystem
{
    int Priority { get; }   // 越小越先初始化，越晚 Shutdown
    void Initialize();
    void Shutdown();
}
```

扩展接口：
- `IGameSystemPreload` → `Preload()`：初始化后预加载
- `IGameSystemUpdate` → `Update(float deltaTime)`：每帧驱动
- `IGameSystemLateUpdate` → `LateUpdate(float deltaTime)`：LateUpdate 驱动

#### `MonoSingleton<T>`（抽象基类）[代码](../GameBase/MonoSingleton.cs#L5-L64)

线程安全的 MonoBehaviour 单例基类。

| 成员 | 说明 |
|------|------|
| `Instance` | 双检锁单例访问，自动创建 GameObject，退出时返回 null |
| `HasInstance` | 是否已存在实例且未退出 |
| `Awake()` | 处理重复实例销毁，标记 `DontDestroyOnLoad`，调用 `OnSingletonAwake()` |
| `OnSingletonAwake()` | 子类重写以自定义初始化 |
| `OnApplicationQuit()` | 标记应用退出，防止退出期间创建实例 |

### 6.2 Core 模块

#### `GameInitializer` [代码](../Core/GameInitializer.cs)

继承 `MonoSingleton<GameInitializer>`，是整个框架的启动入口。

| 成员/方法 | 说明 |
|-----------|------|
| `SystemCount` | 已注册系统数量 |
| `OnSingletonAwake()` | 启动时调用 `DiscoverAndInitializeSystems()` |
| `DiscoverGameSystems()` | 反射扫描 `AppDomain` 所有程序集，收集实现 `IGameSystem` 的非抽象非 MonoBehaviour 类 |
| `RegisterSystem(Type)` | `Activator.CreateInstance` 实例化并按接口分类存入 `_systems`/`_updateSystems`/`_lateUpdateSystems` |
| `InitializeAllSystems()` | 按 `Priority` 升序 `OrderBy` 调用 `Initialize()`，再调用 `IGameSystemPreload.Preload()` |
| `ShutdownAllSystems()` | 按 `Priority` 降序调用 `Shutdown()`，清空列表 |
| `Update()/LateUpdate()` | 每帧驱动对应系统列表 |
| `AddSystem<T>()/RemoveSystem<T>()` | 运行时动态增删系统 |

### 6.3 EventBus 模块

#### `EventBus`（静态类）[代码](../EventSystem/EventBus/EventBus.cs#L32-L174)

线程安全的发布/订阅事件总线。

| 方法 | 说明 |
|------|------|
| `Subscribe<T>(Action<T>, int priority=0)` | 订阅事件，priority 越高越先被调用（订阅后按降序排序） |
| `Unsubscribe<T>(Action<T>)` | 取消订阅 |
| `Publish<T>(T)` | 同步发布（在调用线程），先复制 handler 列表再遍历执行，异常不中断 |
| `PublishAsync<T>(T)` | 异步发布，使用 `ThreadPool.QueueUserWorkItem` |
| `Clear() / Clear<T>()` | 清空所有/某类型 handler |
| `GetHandlerCount<T>() / HasHandler<T>()` | 查询 handler 数量/是否存在 |

`IEvent` 为空标记接口；`EventHandler<T>` 包装 `Action<T>` 与优先级。

### 6.4 ObjectPool 模块

#### `IPool<T>`（接口）[代码](../ObjectPool/Scripts/Core/IPool.cs)

定义池的统一契约：`Count`/`ActiveCount`/`Capacity`/`Get()`/`Release(T)`/`Clear()`/`Preload(int)`。

#### `IPoolObject` / `IGameObjectPoolObject`（接口）[代码](../ObjectPool/Scripts/Core/IPoolObject.cs)

对象生命周期回调：
- `OnGetFromPool()`：从池取出时
- `OnReleaseToPool()`：归还池时
- `OnDestroyFromPool()`：池销毁对象时
- `IGameObjectPoolObject` 额外暴露 `GameObject`/`Transform` 属性

#### `PoolConfig` [代码](../ObjectPool/Scripts/Core/PoolConfig.cs)

| 字段 | 默认 | 说明 |
|------|------|------|
| `initialSize` | 10 | 初始池大小 |
| `maxSize` | 100 | 最大容量，0 表示无限 |
| `autoExpand` | true | 自动扩容 |
| `autoReleaseOnSceneChange` | true | 场景切换自动释放 |
| `autoReleaseInterval` | -1 | 自动释放间隔（秒），-1 禁用 |
| `collectionCheck` | true | 重复释放检查 |

预设：`Default`/`Small(5,20)`/`Medium(20,100)`/`Large(50,500)`/`Unlimited(10,0)`。

#### `GameObjectPool` [代码](../ObjectPool/Scripts/Pool/GameObjectPool.cs)

基于 `Stack<GameObject>` 的 GameObject 池，实现 `IPool<GameObject>, IDisposable`。

| 关键方法 | 说明 |
|----------|------|
| `Get(pos, rot, parent)` | 取对象：池空则按扩容策略 Instantiate，否则 Pop；激活并触发 `IPoolObject.OnGetFromPool` |
| `Release(obj)` | 归还：移出活跃列表，触发 `OnReleaseToPool`，SetActive(false)，入栈或销毁 |
| `ReleaseAll()` | 释放所有活跃对象 |
| `Preload(count)` | 预加载对象入池 |
| `SetReleaseCallback(obj, cb)` | 设置单次释放回调 |
| `Clear() / Dispose()` | 清空并销毁所有对象 |

#### `ObjectPool<T>` [代码](../ObjectPool/Scripts/Pool/ObjectPool.cs)

泛型 C# 对象池，支持自定义 `createFunc`/`actionOnGet`/`actionOnRelease`/`actionOnDestroy`，可选 `collectionCheck`（HashSet 校验重复释放）。提供 `GetHandle()` 返回 `PoolHandle<T>`（IDisposable 自动归还）。

#### `ObjectPoolManager` [代码](../ObjectPool/Scripts/Manager/ObjectPoolManager.cs)

继承 `MonoSingleton`，统一管理命名池。

| 方法 | 说明 |
|------|------|
| `GetOrCreatePool(key, prefab, config)` | 创建/获取 GameObjectPool，含自动 Preload |
| `GetOrCreatePool<T>(key, ...)` | 创建/获取泛型 ObjectPool<T> |
| `GetPool(key) / GetPool<T>(key)` | 获取已存在池 |
| `Spawn(key, prefab, pos, rot)` | 快捷取对象（自动建池） |
| `Despawn(key, obj)` | 快捷归还 |
| `RemovePool(key) / ClearAllPools()` | 移除/清空池 |
| `GetAllPoolInfo()` | 返回所有池信息（供调试窗口） |
| `OnSceneLoaded` | 场景加载时按配置自动释放池对象 |

#### `ListPool<T>` / `DictionaryPool<TKey,TValue>` [代码](../ObjectPool/Scripts/Pool/)

静态线程安全集合池，提供 `Get()`/`Release()`/`Clear()`/`WarmUp(count)` 与 `GetHandle()`（IDisposable 自动归还）。减少高频临时集合的 GC。

#### `PoolExtensions` [代码](../ObjectPool/Scripts/Extension/PoolExtensions.cs)

为 `GameObject` 提供扩展方法：`GetFromPool`/`ReleaseToPool`/`ReleaseToPoolDelayed`/`CreatePool`。

#### `PoolEvents` [代码](../ObjectPool/Scripts/Extension/PoolEvents.cs)

静态事件钩子：`OnPoolCreated`/`OnPoolRemoved`/`OnAllPoolsCleared`/`OnObjectGet`/`OnObjectRelease`，供编辑器调试窗口订阅。

#### 编辑器工具

- `PoolDebuggerWindow`（菜单 Tools/ObjectPool/调试窗口）：池列表、性能统计（命中率）、设置三标签页 [代码](../ObjectPool/Editor/PoolDebuggerWindow.cs)
- `ObjectPoolEditor`：编辑器扩展 [代码](../ObjectPool/Editor/ObjectPoolEditor.cs)

### 6.5 SourceLoad 模块

#### `IResourceLoader`（接口）[代码](../SourceLoad/IResourceLoader.cs)

`Load<T>`/`LoadAsync<T>`/`Unload` 三方法。

#### `ResourcesLoader` [代码](../SourceLoad/ResourcesLoader.cs)

默认实现，委托 `UnityEngine.Resources.Load/LoadAsync/UnloadAsset`。

#### `ResourceManager`（静态门面）[代码](../SourceLoad/ResourceManager.cs)

| 方法 | 说明 |
|------|------|
| `Initialize()` | 静态构造自动调用，创建默认 `ResourcesLoader` |
| `SetLoader(loader)` | 注入自定义加载器（如 Addressables） |
| `Load<T>(path)` | 同步加载 |
| `LoadAsync<T>(path, onComplete)` | 异步加载 |
| `Unload(asset)` | 卸载资源 |

### 6.6 Data/Config 模块

#### `GameSettingConfig` [代码](../Data/Config/GameSettingConfig.cs)

`ScriptableObject`，CreateAssetMenu 路径 `Config/GameSettingConfig`。

| 子配置 | 字段 | 默认值 |
|--------|------|--------|
| `AudioSettings` | masterVolume/bgmVolume/sfxVolume/startupBGMPath | 1/1/1/"Audio/BGM/B_001" |
| `PoolSettings` | audioInitialPoolSize/audioMaxPoolSize | 10/30 |
| `UISettings` | startupPanelName/enablePanelPool/panelPoolInitialSize | "MainMenuPanel"/true/3 |
| `DataSettings` | enableCache/persistentFolderName/autoSaveInterval | true/"GameData"/60 |

### 6.7 DataManager 模块

#### `DataManager` [代码](../DataManager/DataManager.cs)

`IGameSystem`（Priority=50），线程安全懒单例。

| 方法 | 说明 |
|------|------|
| `LoadConfig<T>(path)` | 从 Resources 加载配置，`enableCache` 时缓存（键 `Config:{path}`） |
| `ClearConfigCache()` | 清空配置缓存 |
| `Register<T>(key, data)` / `Get<T>(key)` / `TryGet<T>` / `Unregister` / `Contains` | 运行时键值数据管理（如关卡临时数据） |
| `ClearRuntimeData()` | 清空运行时数据 |

> **约定**：所有 `GameSettingConfig` 访问应通过 `DataManager.Instance.LoadConfig<GameSettingConfig>("Configs/GameSettingConfig")`，以利用其缓存；其他模块不应直接调用 `ResourceManager.Load`。

#### `SaveManager` [代码](../DataManager/SaveManager.cs)

`IGameSystem` + `IGameSystemUpdate`（Priority=51），线程安全懒单例。

| 成员/方法 | 说明 |
|-----------|------|
| `MaxSaveSlots` | 3（硬编码） |
| `CurrentSlotIndex` / `HasValidSave` / `HasUnsavedChanges` | 当前槽状态 |
| `OnAutoSaveRequested` | 自动保存事件（外部订阅并提供数据） |
| `SelectSlot(index)` | 选择当前存档槽 |
| `LoadSaveData<T>(slotIndex)` | 加载存档（不存在则 `new T()`） |
| `SaveSaveData<T>(slotIndex, data)` | 保存存档，更新槽信息 |
| `GetCurrentSaveData<T>() / SaveCurrentData<T>(data)` | 基于当前槽的便捷读写 |
| `MarkDirty()` | 标记有未保存变更 |
| `AutoSave()` | 触发自动保存事件 |
| `DeleteSlot(index)` | 删除存档槽目录与信息 |
| `Update(deltaTime)` | 按配置间隔触发自动保存 |
| `Shutdown()` | 退出时若有未保存变更则自动保存 |

存档目录：`Application.persistentDataPath/{persistentFolderName}/Slot_{index}/{DataName}.json`，槽信息：`Slot_{index}_info.json`。

#### `ISaveData`（接口）[代码](../DataManager/SaveManager.cs#L384-L388)

```csharp
public interface ISaveData
{
    string lastSaveTime { get; set; }
    float playTime { get; set; }
}
```

`GameSaveData` 为其默认实现（字段 TODO 待补充）。

#### `SerializationUtility`（静态）[代码](../DataManager/SerializationUtility.cs)

Newtonsoft.Json 封装：`Serialize`/`Deserialize`/`SaveToFile`（Indented 格式，自动建目录）/`LoadFromFile`/`FileExists`/`DeleteFile`/`DeleteDirectory`，所有方法含异常捕获与日志。

### 6.8 Audio 模块

#### `AudioManager` [代码](../Audio/AudioManager.cs)

`MonoSingleton<AudioManager>`，BGM/SFX 分离。

| 成员/方法 | 说明 |
|-----------|------|
| `MasterVolume / BGMVolume / SFXVolume` | 音量属性，set 时自动 Clamp01 并更新 |
| `Initialize()` | 从 DataManager 加载配置，设置音量与池配置，播放启动 BGM，初始化 SFX 池 |
| `PlayBGM(clip, config)` / `StopBGM` / `PauseBGM` / `ResumeBGM` / `IsBGMPlaying` | BGM 控制 |
| `PlaySFX(clip, config)` / `PlaySFXAtPosition` / `StopSFX` / `StopAllSFX` | SFX 控制（基于对象池） |
| `StopAll` / `PauseAll` / `ResumeAll` | 全局控制 |
| `SetVolumeSettings(master, bgm, sfx)` | 批量设置音量 |
| `Update()` | 每帧回收播放完成的 SFX 到池 |
| `RecycleFinishedSFX()` | 遍历活跃 SFX，未播放则 Release |

SFX 池 key 为 `"AudioSourcePool"`，预制体为动态创建的 `PooledAudioSource` GameObject。

#### `AudioSystem` [代码](../Audio/AudioSystem.cs)

`IGameSystem`（Priority=1000）包装器，`Initialize` 创建 `AudioManager.Instance` 并调用其 `Initialize`；`Shutdown` 调用 `AudioManager.Shutdown`。

#### `PooledAudioSource` [代码](../Audio/PooledAudioSource.cs)

`MonoBehaviour, IGameObjectPoolObject`，封装 `AudioSource`，实现池生命周期回调。`Play(clip, volume, pitch, loop, spatialBlend, priority)` 一次性配置并播放。

#### `SoundConfig` [代码](../Audio/SoundConfig.cs)

可序列化音效参数：volume/pitch/loop/spatialBlend/priority。预设：`Default`/`BGM(loop=true)`/`SFX(loop=false)`。

### 6.9 UI 模块

#### `BasePanel`（抽象）[代码](../UI/BasePanel.cs)

`MonoBehaviour` 面板基类，内置生命周期状态机。

| 状态 | 枚举 `UILifeCycleState` |
|------|--------------------------|
| None → Opening → Opened → Paused → Resumed → Closing → Closed | 7 态 |

| 方法 | 说明 |
|------|------|
| `UIName`（抽象） | 面板唯一名 |
| `InitUI()`（抽象） | 初始化 UI（Awake 调用） |
| `OpenPanel()` | Opening→SetActive(true)→OnBeforeOpen→Opened→OnOpened |
| `ClosePanel()` | 重复关闭守卫→Closing→OnBeforeClose→SetActive(false)→Closed→Destroy |
| `OnEnable/OnDisable` | Opened↔Paused/Resumed 切换 |
| 虚方法 | `OnBeforeOpen/OnOpened/OnPause/OnResume/OnBeforeClose` 供子类重写 |

#### `BaseUIManager` [代码](../UI/BaseUIManager.cs)

`IGameSystem`（Priority=2000），单例。

| 成员/方法 | 说明 |
|-----------|------|
| `UIRoot` | 查找/创建 Canvas 作为面板父级 |
| `PanelDict` | 只读面板字典（已封装，OPT-001 已解决） |
| `RegisterCustomPath(name, path)` | 注册面板自定义加载路径 |
| `OpenPanel(name)` | 已开则激活；池有则复用；否则 Load Prefab→Instantiate→OpenPanel→分配 SortingOrder |
| `ClosePanel(name)` | 启用池则归还池，否则 ClosePanel |
| `CloseAllPanel()` | 关闭所有面板 |
| `IsPanelOpened / GetPanel` | 查询 |
| `PreloadPanel(name)` | 预加载面板到池 |
| `ClearPool()` | 清空面板池 |
| `Initialize()` | 从配置读取 `enablePanelPool`/`panelPoolInitialSize`/`startupPanelName`，打开启动面板 |
| `Shutdown()` | 关闭并销毁所有面板与池对象 |

面板 Prefab 默认路径 `Resources/Prefabs/UI/{name}`，SortingOrder 自增分配。

#### `MainMenuPanel` [代码](../UI/MainMenuPanel.cs)

`BasePanel` 示例实现，`UIName="MainMenuPanel"`，`InitUI` 暂为空（待补充）。

---

## 7. 启动流程与生命周期

### 7.1 启动时序

```
Unity 加载场景
      │
      ▼
GameInitializer.Awake()  (DontDestroyOnLoad 单例)
      │
      ▼
DiscoverGameSystems()  反射扫描所有程序集
收集所有 IGameSystem 实现类（排除 MonoBehaviour）
      │
      ▼
InitializeAllSystems()  按 Priority 升序初始化
      │
      ├─ DataManager   (Priority 50)  加载配置与缓存设置
      ├─ SaveManager    (Priority 51)  初始化存档目录与槽信息
      ├─ AudioSystem    (Priority 1000) 创建 AudioManager，加载音量，播放启动 BGM
      └─ BaseUIManager  (Priority 2000) 打开启动面板 MainMenuPanel
      │
      ▼
InitializeAllSystems() 第二阶段：调用 IGameSystemPreload.Preload()
      │
      ▼
游戏运行中：每帧 Update/LateUpdate 驱动对应系统
      │
      ▼
OnDestroy() → ShutdownAllSystems() 按 Priority 降序 Shutdown
```

### 7.2 已知系统优先级

| 系统 | Priority | 角色 |
|------|----------|------|
| DataManager | 50 | 配置加载、运行时数据缓存 |
| SaveManager | 51 | 存档读写、自动保存 |
| AudioSystem | 1000 | BGM + SFX（包装 AudioManager） |
| BaseUIManager | 2000 | 面板开关与池生命周期 |

> 注：CLAUDE.md 中标注 AudioManager Priority=100，但源码 `AudioSystem` 实际为 1000，以源码为准。

### 7.3 配置访问约定

所有模块对 `GameSettingConfig` 的访问统一走 `DataManager.Instance.LoadConfig<GameSettingConfig>("Configs/GameSettingConfig")`，以利用其缓存机制，避免重复 `Resources.Load`。

---

## 8. 设计模式应用

| 模式 | 应用位置 | 说明 |
|------|----------|------|
| 单例模式 | 所有 Manager、DataManager、SaveManager、BaseUIManager | 全局唯一访问点 |
| 反射自动注册 | GameInitializer | 零配置发现系统 |
| 工厂模式 | ResourceManager / ObjectPool | 资源与对象创建抽象 |
| 策略模式 | IResourceLoader | 多种加载策略可切换 |
| 观察者模式 | EventBus / PoolEvents | 事件驱动解耦通信 |
| 对象池模式 | ObjectPool 全模块 | 复用对象减少 GC |
| 接口隔离 | IGameSystem 系列接口 | 职责分离，可选能力组合 |
| 包装器模式 | AudioSystem 包装 AudioManager | IGameSystem 与 MonoSingleton 桥接 |
| 状态机模式 | BasePanel UILifeCycleState | 面板状态流转 |
| Handle 模式 | PoolHandle / ListPoolHandle | IDisposable 自动归还 |

---

## 9. 项目运行方式

### 9.1 环境要求

- Unity Editor 2022.3.42f1c1（见 [ProjectSettings/ProjectVersion.txt](../../../ProjectSettings/ProjectVersion.txt)）
- URP 14.0.11 渲染管线
- Newtonsoft Json 包（已声明于 manifest.json）

### 9.2 打开项目

1. 使用 Unity Hub 添加项目目录 `Game/PVZ_GAME_ALL/`。
2. 选择 Unity 2022.3.42f1c1 版本打开。
3. 等待包导入与编译完成。

> 项目未配置 CLI 构建流水线，需通过 Unity Editor 或 IDE 打开 `PVZ_GAME_ALL.sln`。

### 9.3 运行游戏

1. 在 Unity Editor 中打开场景 [Assets/Scenes/Test.unity](../../Scenes/Test.unity)。
2. 点击 Play 按钮。
3. `GameInitializer`（挂载于 `Prefabs/core/GAMEINIT.prefab`）自动启动所有系统：
   - 加载配置 → 初始化存档目录 → 播放启动 BGM → 打开 MainMenuPanel。

### 9.4 配置调整

通过 `Assets/Resources/Configs/GameSettingConfig.asset` 调整：
- 音频音量与启动 BGM 路径
- AudioSource 对象池初始/最大容量
- 启动面板名、是否启用面板池
- 配置缓存开关、存档目录名、自动保存间隔

### 9.5 编辑器调试

- 对象池调试窗口：菜单 `Tools/ObjectPool/调试窗口`（仅 Play 模式有效）
  - 池列表：查看每个池缓存/活跃/容量，预加载或清空
  - 性能统计：获取/释放/创建次数与命中率
  - 设置：自动刷新与 ListPool 预热

---

## 10. 扩展指南

### 10.1 添加新游戏系统

1. 在模块目录创建新 `.asmdef`，声明 `references` 依赖。
2. 实现 `IGameSystem`（及可选 `IGameSystemUpdate`/`IGameSystemLateUpdate`/`IGameSystemPreload`）。
3. 设置合适 `Priority`（参考已知优先级）。
4. `GameInitializer` 自动发现并初始化，无需手动注册。

```csharp
using GameBase;

public class MyNewSystem : IGameSystem
{
    public int Priority => 1500;
    public void Initialize() { /* ... */ }
    public void Shutdown() { /* ... */ }
}
```

### 10.2 添加新配置

1. 在 `GameSettingConfig.cs` 中新增配置类与字段。
2. 在 Unity 中更新 `GameSettingConfig.asset`。
3. 通过 `DataManager.Instance.LoadConfig<GameSettingConfig>("Configs/GameSettingConfig")` 读取。

### 10.3 添加新 UI 面板

1. 创建 Prefab 放于 `Resources/Prefabs/UI/{PanelName}.prefab`，挂载继承 `BasePanel` 的脚本。
2. 实现 `UIName`（与 Prefab 名一致）与 `InitUI`，按需重写生命周期方法。
3. 调用 `BaseUIManager.Instance.OpenPanel("{PanelName}")` 打开；非默认路径用 `RegisterCustomPath` 注册。

### 10.4 添加新存档数据类型

1. 实现类继承 `ISaveData`（含 `lastSaveTime`/`playTime`），可参考 `GameSaveData`。
2. 使用 `SaveManager.Instance.SelectSlot(i)` 选槽。
3. `SaveManager.Instance.SaveCurrentData(data)` 保存、`GetCurrentSaveData<T>()` 读取。
4. 订阅 `SaveManager.Instance.OnAutoSaveRequested` 提供自动保存数据。

### 10.5 切换资源加载策略

实现 `IResourceLoader`，调用 `ResourceManager.SetLoader(loader)` 注入即可（如 Addressables）。

---

## 11. 测试

### 11.1 测试框架

- Unity Test Framework `com.unity.test-framework@1.1.33`
- EditMode 测试程序集：[Tests.EditMode.asmdef](../Test/EditMode/Tests.EditMode.asmdef)

### 11.2 测试文件

| 文件 | 覆盖内容 |
|------|----------|
| [EventBusTests.cs](../Test/EditMode/EventBusTests.cs) | 订阅/发布/取消/多订阅/优先级/事件隔离/HasHandler/Clear |
| [ObjectPoolTests.cs](../Test/EditMode/ObjectPoolTests.cs) | 对象池取还/容量/预加载 |
| [SerializationUtilityTests.cs](../Test/EditMode/SerializationUtilityTests.cs) | JSON 序列化与文件读写 |

### 11.3 运行测试

Unity Editor → `Window → General → Test Runner → EditMode → Run All`。

---

## 12. 已知优化项

详见 [框架优化与问题追踪.md](框架优化与问题追踪.md)。摘要：

| 编号 | 模块 | 状态 | 说明 |
|------|------|------|------|
| OPT-001 | UI | ✅ 已解决 | `_panelDict` 已封装为 private + 只读访问器 |
| OPT-002 | SourceLoad | ⏳ 待处理 | 待实现 Addressables 加载器 |
| OPT-003 | DataManager | ⏳ 待处理 | 存档版本管理与迁移机制 |
| OPT-004 | UI | ⏳ 待处理 | 分层 UI 管理（背景/普通/弹窗/顶层） |
| OPT-005 | SourceLoad | ⏳ 待处理 | 资源缓存字典避免重复加载 |
| OPT-006 | UI | ⏳ 待处理 | 面板栈管理支持返回 |
| OPT-007 | Core | ⏳ 待处理 | 系统依赖声明自动解析初始化顺序 |
| BUG-001 | DataManager | ✅ 已解决 | Newtonsoft.Json asmdef 引用缺失 |

---

## 附录：相关文档索引

| 文档 | 说明 |
|------|------|
| [01-Core 模块使用指南](01-Core模块使用指南.md) | 系统初始化与生命周期 |
| [02-Audio 模块使用指南](02-Audio模块使用指南.md) | 音频播放与管理 |
| [03-EventBus 模块使用指南](03-EventBus模块使用指南.md) | 事件发布订阅 |
| [04-ObjectPool 模块使用指南](04-ObjectPool模块使用指南.md) | 对象池使用 |
| [05-SourceLoad 模块使用指南](05-SourceLoad模块使用指南.md) | 资源加载 |
| [06-UI 模块使用指南](06-UI模块使用指南.md) | UI 面板管理 |
| [07-DataManager 模块使用指南](07-DataManager模块使用指南.md) | 数据与存档管理 |
| [架构分析报告](架构分析报告.md) | 各模块评级与优化建议 |
| [框架优化与问题追踪](框架优化与问题追踪.md) | 优化计划与问题记录 |
| [CLAUDE.md](../../../CLAUDE.md) | Claude Code 协作指南 |
