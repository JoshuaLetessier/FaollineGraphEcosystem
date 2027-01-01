# Changelog

All notable changes to this project will be documented in this file.

## [Unreleased]

### Changed — BREAKING
- The packages are now `com.faolline.save.core`, `.json` and `.playerprefs`; the assemblies are named after them.
- Namespaces: `SaveSystem` → `Faolline.Save`, `SaveSystem.SSJson` → `Faolline.Save.Json`,
  `SaveSystem.SSPlayerPrefs` → `Faolline.Save.Prefs`.
- Unity 6000.7 minimum.
- Saves written by v1 are read unchanged.

### Removed — BREAKING
- The `Window > Save System Modules` window; use `Window > Faolline > Graph Ecosystem Modules`.

## [Unreleased]

### ⚠️ Note for third-party `ISaveSystem<T>` implementations
`GetAllKeys()`, `SaveAsync()` and `LoadAsync()` were added as required interface members.
Consumers who only use `SaveManager<T>` with the provided JSON/PlayerPrefs backends are
unaffected, but any custom `ISaveSystem<T>` implementation outside this repo needs these new
members to keep compiling. Worth factoring in when picking the next version number.

### 🔒 Security
- Fixed a path traversal vulnerability in `JsonSaveSystem<T>`: a key containing path separators
  (e.g. `"../../secret"`) could escape the `Saves/` directory. Keys are now validated and the
  resolved path is checked to stay inside the save directory.

### ✨ Added
- `ISaveSystem<T>.GetAllKeys()` to enumerate existing save slots, plus
  `SaveManager<T>.GetAllKeys()` / `GetAllKeysFrom<TSystem>()`.
- Async Save/Load: `ISaveSystem<T>.SaveAsync`/`LoadAsync`, backed by real async file I/O in
  `JsonSaveSystem<T>`; `SaveManager<T>.SaveAsync`/`LoadAsync`/`LoadFromAsync` broadcast to all
  registered backends in parallel.
- JSON schema versioning and migration: `JsonSaveSystem<T>` save files are now wrapped in a
  versioned envelope; `RegisterMigration(fromVersion, transform)` migrates older saves forward.
  Fully backward compatible with saves written before this feature (no config needed).
- `WithJson()` / `WithPlayerPrefs()` fluent extension methods on `SaveManager<T>`.
- `SaveService`: aggregates multiple `SaveManager<T>` instances (one per data type) behind a
  single entry point, with `DeleteSlot(key)` / `SlotExists(key)` / `GetAllSlotKeys()` to operate
  on one save slot across every registered manager at once (e.g. when the same key represents
  one save slot spread across `GameSettings`/`PlayerProgress`/`Inventory`). Backed by a new
  non-generic `ISaveManager` interface implemented by `SaveManager<T>`.
- Configurable `saveDirectory` on `JsonSaveSystem<T>` (still defaults to
  `Application.persistentDataPath + "/Saves/"`).
- `SaveSystemLog.Verbose` flag to silence informational logs across both backends without
  touching their source; error logs are unaffected.
- "Basic Usage" samples for the JSON and PlayerPrefs modules, importable from the Package
  Manager.
- Save Browser Editor window (`Window > Save System > Save Browser (JSON)`): list, preview,
  delete or wipe JSON save files - now also shows a slot's metadata and screenshot thumbnail,
  and cleans up the screenshot sidecar on delete/wipe.
- Save slot metadata and screenshot on `JsonSaveSystem<T>`: `Save(key, data, metadata,
  screenshotPng)` writes an optional `SaveMetadata` (auto-filled `SavedAtUtc`, caller-supplied
  `SlotName`/`PlaytimeSeconds`) into the save envelope and an optional `<key>.png` sidecar.
  `GetMetadata(key)` reads it back without deserializing the full `T` payload, and
  `GetAllKeysWithMetadata()` pairs every key with its metadata for a "Load Game" menu. Doesn't
  touch `ISaveSystem<T>` at all - it's an overload/extra methods on the concrete class, so this
  one is *not* a breaking change for third-party implementations.
- `LICENSE` file (MIT, matching `package.json`).
- 130+ EditMode unit tests across all three packages.

### 🐛 Fixed
- `SaveSystemEditor.asmdef` referenced a nonexistent assembly (`"com.faolline.savesystem"`
  instead of `"SaveSystemCore"`), breaking the editor assembly reference.
- `SaveSystemModuleSelector.UpdateManifest()` patched `manifest.json` with naive
  `string.Replace`, which could corrupt the file; now uses proper JSON parsing.
- `JsonSaveSystem.DeleteAll()` deleted every file in `Saves/` regardless of extension; now
  scoped to `*.json`.
- `TransformDto`'s comments said "world position/rotation" while the converter reads/writes
  local space; comment corrected.

### 📝 Changed
- Clarified (README + code comment) that `JsonSaveSystem`'s SHA-256 checksum protects against
  accidental corruption only, not tampering/cheating — there's no secret key involved.

## [1.0.0] - 2024-03-14
### 🚀 Initial Release
- Added **SaveManager<T>** for generic data saving.
- Implemented **JSONSaveSystem** for file-based saving.
- Implemented **PlayerPrefsSaveSystem** for lightweight preferences saving.
- Integrated **Unity Package Manager (UPM)** compatibility.
- Integrated **SaveSystemModuleSelector** to select any modules.
