# Save System for Unity

🎮 A **modular save system for Unity**, supporting multiple storage methods (JSON, PlayerPrefs, and more).  
Easily extendable and configurable through Unity's **Package Manager (UPM)**.

---

## 📌 Features

✅ **Modular system** – Select only the save methods you need (JSON, PlayerPrefs, SQLite, etc.).  
✅ **Automatic package installation** via Unity Package Manager (UPM).  
✅ **Built-in UI** to enable/disable save methods from Unity's Editor.  
✅ **Generic `SaveManager<T>` architecture**, compatible with any data type.  
✅ **Fluent setup** – `new SaveManager<T>().WithJson().WithPlayerPrefs()`, no manual `Register()` boilerplate.  
✅ **Async Save/Load** on top of the regular sync API, for large files without hitching the main thread.  
✅ **JSON schema versioning** with a migration hook for when `T`'s shape changes between game versions.  
✅ **Save slot metadata** (date, playtime, slot name) and an optional screenshot per JSON save, readable without deserializing the full save data — handy for a "Load Game" menu.  
✅ **Save Browser** Editor window to inspect, delete or wipe JSON save files without digging through `persistentDataPath`.  

---

## 📂 Installation

### 📌 Method 1: Using Unity Package Manager (UPM)
1. **Open Unity**, go to `Window > Package Manager`.
2. Click on **"Add package from Git URL..."**.
3. Enter the following URL:
   ```
   https://github.com/JoshuaLetessier/UnitySaveSystem.git?path=/Packages/com.faolline.savesystem.core
   ```
4. Click **Add**, and Unity will install the core package.

🔹 **To add specific save methods**, use the **Save System Modules window** inside Unity (`Window > Save System Modules`).  

---

### 📌 Method 2: Local Installation
1. **Download this repository**.
2. Move the `com.faolline.savesystem` folder into your project's `Packages/` directory.
3. Open `Window > Package Manager`, then click **"Add package from disk..."**.
4. Select `package.json`.

---

## 🚀 Usage

### 📌 1️⃣ Enable Modules via Unity's UI
1. Open **`Window > Save System Modules`**.
2. Check the save methods you want (JSON, PlayerPrefs, etc.).
3. Click **"Apply Changes"**, Unity will auto-install the selected modules.

---

### 📌 2️⃣ Declare a `SaveManager<T>`
```csharp
SaveManager<GameSettings> settingsManager = new SaveManager<GameSettings>()
    .WithJson()
    .WithPlayerPrefs();
```
Equivalent to (and still fully supported, e.g. if you need to pass constructor arguments):
```csharp
SaveManager<GameSettings> settingsManager = new SaveManager<GameSettings>();
settingsManager.Register(new JsonSaveSystem<GameSettings>());
settingsManager.Register(new PlayerPrefsSaveSystem<GameSettings>());
```
Each module also ships a **Basic Usage** sample (Package Manager → select the module → *Samples* tab → *Import*) with a runnable end-to-end example.

---

### 📌 3️⃣ Save and Load Data
```csharp
settingsManager.Save("game_settings", new GameSettings { Volume = 80.0f, Fullscreen = true });

if (settingsManager.Exists("game_settings"))
{
    var result = settingsManager.Load("game_settings");

    if (result.TryGet<JsonSaveSystem<GameSettings>>(out var data))
    {
        Debug.Log($"📂 Loaded from JSON: Volume={data.Volume}");
    }
}
```

---

### 📌 4️⃣ Save Slot Metadata & Screenshot (JSON only)
For a "Load Game" menu, `JsonSaveSystem<T>` lets you attach metadata and a screenshot at save
time, and read them back without deserializing the full `T` payload:
```csharp
var jsonSystem = new JsonSaveSystem<GameSettings>();

jsonSystem.Save("slot1", data,
    metadata: new SaveMetadata { SlotName = "Chapter 2", PlaytimeSeconds = 3600 },
    screenshotPng: capturedScreenshotBytes); // optional, written as slot1.png

foreach (var (key, metadata) in jsonSystem.GetAllKeysWithMetadata())
{
    Debug.Log($"{key}: {metadata?.SlotName} - {metadata?.SavedAtUtc}");
}
```
`SavedAtUtc` is filled in automatically; `SlotName` and `PlaytimeSeconds` are game-specific and
left to you to provide. Saving without metadata (the plain `Save(key, data)` overload) still
works exactly as before.

---

## 📦 Available Modules
| Module Name | Description |
|-------------|------------|
| **JSON Save System** | Saves data to JSON files. |
| **PlayerPrefs Save System** | Uses Unity's PlayerPrefs system. |

---

## 🗂 Save Browser (JSON)

Once the JSON module is installed, `Window > Save System > Save Browser (JSON)` opens an Editor
window listing every `*.json` save file, with a raw content preview, the slot's metadata and
screenshot thumbnail (if any was saved), per-file delete, and a "Wipe all saves" button for
quick dev/test iteration — deleting or wiping also removes the matching screenshot sidecar.
PlayerPrefs isn't covered here: PlayerPrefs
has no key-enumeration API, so there's nothing to browse outside of a live
`PlayerPrefsSaveSystem<T>` instance — use Unity's own **Edit > Clear All PlayerPrefs** for that
backend in the meantime.

---

## 🔒 Data Integrity vs. Anti-Cheat

`JsonSaveSystem<T>` appends a SHA-256 checksum to every save file and rejects the file on load
if it doesn't match. This protects against **accidental corruption** (disk errors, truncated
writes, a copy interrupted mid-transfer) — it is **not** an anti-cheat measure. The checksum is
computed with no secret key, so anyone editing their own save file can recompute a valid
checksum for the tampered data. If you need to guard against players editing their own saves,
that requires actual encryption/signing (planned as a separate module, see below).

---

## 📜 License
This project is licensed under the **MIT License**. You are free to use, modify, and distribute it in your projects.

---

### 🚀 Future Improvements
- 🔐 **Encryption module** for secured save files.
- ☁ **Cloud storage support** (Firebase, Google Drive, AWS).
- 📂 **Multiple storage backends** (SQL, NoSQL, Binary).
