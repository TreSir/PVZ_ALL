# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

A Plants vs Zombies (PVZ) 2D game built with Unity 2022.3+ using URP 14.0 and Newtonsoft.Json.

## Build & Test

```bash
# No CLI build pipeline configured. Open PVZ_GAME_ALL.sln in an IDE or Unity Editor.
# Unity Test Framework (com.unity.test-framework@1.1.33) installed.
# EditMode tests under Assets/Scripts/Test/EditMode/ (Tests.EditMode asmdef).
# Run via Unity Editor → Window → General → Test Runner → EditMode → Run All.
```

## Architecture: Modular Assembly-Based System

All code under `Assets/Scripts/` is split into independent C# assemblies via `.asmdef` files. Each assembly defines its own namespace and explicit dependencies. `Assembly-CSharp` is the catch-all for scripts without an asmdef (e.g., `TestUI.cs`, `MainMenuPanel.cs`).

### Assembly Dependency Graph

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
```

### Boot Sequence (`Core/GameInitializer`)

`GameInitializer` is a `DontDestroyOnLoad` MonoBehaviour singleton. On `Awake()`, it:

1. Uses reflection (`System.Reflection`) to discover all classes implementing `IGameSystem` across all loaded assemblies
2. Instantiates each via `Activator.CreateInstance`
3. Sorts by `Priority` ascending and calls `Initialize()` in order
4. Then calls `Preload()` on systems implementing `IGameSystemPreload`
5. On shutdown (`OnDestroy`), calls `Shutdown()` in reverse priority order
6. Each frame, drives `Update(float deltaTime)` on `IGameSystemUpdate` systems, then `LateUpdate` on `IGameSystemLateUpdate` systems

### Core Interfaces (`GameBase/IGameSystem`)

```csharp
public interface IGameSystem
{
    int Priority { get; }   // Lower = earlier init, later shutdown
    void Initialize();
    void Shutdown();
}
// Optional extended interfaces:
// IGameSystemPreload  → Preload()
// IGameSystemUpdate   → Update(float deltaTime)
// IGameSystemLateUpdate → LateUpdate(float deltaTime)
```

### `MonoSingleton<T>` Base Class

`GameBase/MonoSingleton<T>` provides the repeating MonoBehaviour singleton pattern (thread-safe Instance, auto-create, DontDestroyOnLoad, application-quitting guard). Inherit from it, override `OnSingletonAwake()` for custom init, and override `OnDestroy()` with `base.OnDestroy()` for custom cleanup.

### Known System Priorities

| System | Priority | Role |
|--------|----------|------|
| DataManager | 50 | Config loading, runtime data cache |
| SaveManager | 51 | Save/load data to persistent storage, auto-save |
| AudioManager | 100 | BGM + SFX via object pool |
| BaseUIManager | 2000 | Panel open/close/pool lifecycle |

### Event System (`EventBus/EventBus`)

Static, thread-safe pub/sub. `IEvent` is a marker interface. Handlers are `Action<T>` callbacks with optional priority (higher = called first). `Publish` is synchronous on the calling thread; `PublishAsync` uses `ThreadPool.QueueUserWorkItem`.

### Object Pool (`ObjectPool/`)

- `ObjectPoolManager` — Singleton that manages named pools. `GetOrCreatePool(key, prefab, config)` returns a `GameObjectPool`.
- `GameObjectPool` — Stack-based pool for Unity GameObjects. Supports auto-expand, max cap, preload, release callbacks.
- `ObjectPool<T>` — Generic pool for plain C# objects.
- `IPoolObject` / `IGameObjectPoolObject` — Lifecycle callbacks: `OnGetFromPool()`, `OnReleaseToPool()`, `OnDestroyFromPool()`.
- Editor tools under `ObjectPool.Editor/`: `PoolDebuggerWindow` and `ObjectPoolEditor`.

### Resource Loading (`SourceLoad/`)

`ResourceManager` is a static facade wrapping `IResourceLoader`. Default implementation is `ResourcesLoader` (delegates to `UnityEngine.Resources.Load`). Call `SetLoader()` to inject a different loader (e.g., Addressables).

### UI Framework (`UI/`)

- `BaseUIManager` (IGameSystem, Priority 2000) — Opens/closes/preloads panels, manages an optional object pool for panels. Panels are loaded from `Resources/Prefabs/UI/` by default. Custom paths can be registered via `RegisterCustomPath()`.
- `BasePanel` — Abstract MonoBehaviour panels with a lifecycle state machine: `None → Opening → Opened → Paused → Resumed → Closing → Closed`. Override `InitUI()`, `OnBeforeOpen()`, `OnOpened()`, `OnPause()`, `OnResume()`, `OnBeforeClose()`.
- `UILifeCycleState` — Enum tracking panel state.

### Configuration (`Data/Config/GameSettingConfig`)

A `ScriptableObject` (Asset Menu: "Config/GameSettingConfig") stored at `Resources/Configs/GameSettingConfig`. Controls:
- **Audio**: master/BGM/SFX volume, startup BGM path
- **Pool**: audio pool initial/max size
- **UI**: startup panel name, panel pool toggle and size
- **Data**: cache toggle, persistent folder name, auto-save interval

### Data & Save System (`DataManager/`)

- `DataManager` — IGameSystem (Priority 50). Loads and caches `ScriptableObject` configs from Resources via `LoadConfig<T>(path)`. Manages runtime key-value data via `Register<T>(key, data)` / `Get<T>(key)`. All loaded configs are cached when `DataSettings.enableCache` is true.
- `SaveManager` — IGameSystem + IGameSystemUpdate (Priority 51). 3 save slots stored at `Application.persistentDataPath/GameData/`. Supports `SelectSlot()`, `SaveSaveData<T>()` / `LoadSaveData<T>()`, auto-save via `OnAutoSaveRequested` event. Data objects must implement `ISaveData` (has `lastSaveTime` and `playTime`).
- `SerializationUtility` — Static Newtonsoft.Json wrapper for serialize/deserialize/file I/O.

### Audio (`Audio/`)

`AudioManager` is an `IGameSystem` (Priority 100) inheriting from `MonoSingleton<AudioManager>`. BGM uses a dedicated `AudioSource` on the manager GameObject (created in `OnSingletonAwake`). SFX uses a `GameObjectPool` of `PooledAudioSource` (implements `IGameObjectPoolObject`). `SoundConfig` has static presets: `SoundConfig.BGM` (loop=true) and `SoundConfig.SFX` (loop=false).

### Config Loading Convention

All `GameSettingConfig` access is centralized through `DataManager.Instance.LoadConfig<GameSettingConfig>("Configs/GameSettingConfig")`. Other modules (AudioManager, BaseUIManager) should **not** call `ResourceManager.Load<GameSettingConfig>` directly — always go through DataManager to benefit from its caching.

## Adding a New Game System

1. Create a new `.asmdef` in the module directory with appropriate `references`
2. Implement `IGameSystem` (and optionally `IGameSystemUpdate`, `IGameSystemLateUpdate`, `IGameSystemPreload`)
3. Set an appropriate `Priority` (see existing priorities for ordering)
4. `GameInitializer` will auto-discover and initialize it — no manual registration needed
