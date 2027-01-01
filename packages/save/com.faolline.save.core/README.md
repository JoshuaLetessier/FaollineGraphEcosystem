# Save System for Unity

🎮 A **modular save system for Unity**, supporting multiple storage methods (JSON, PlayerPrefs, and more).  
Easily extendable and configurable through Unity's **Package Manager (UPM)**.

---

## 📌 Features

✅ **Modular system** – Select only the save methods you need (JSON, PlayerPrefs, SQLite, etc.).  
✅ **Generic `SaveManager<T>` architecture**, compatible with any data type.  

---

## 📂 Installation

Add the packages you need from the Package Manager (**Add package from git URL**), the core first:

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/save/com.faolline.save.core
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/save/com.faolline.save.json
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/save/com.faolline.save.playerprefs
```

With the graph packages installed, **Window > Faolline > Graph Ecosystem Modules** adds them for you.

---

## 🚀 Usage

### 📌 1️⃣ Declare a `SaveManager<T>`
```csharp
SaveManager<GameSettings> settingsManager = new SaveManager<GameSettings>();
settingsManager.Register(new JsonSaveSystem<GameSettings>());
settingsManager.Register(new PlayerPrefsSaveSystem<GameSettings>());
```

---

### 📌 2️⃣ Save and Load Data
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

## 📦 Available Modules
| Module Name | Description |
|-------------|------------|
| **JSON Save System** | Saves data to JSON files. |
| **PlayerPrefs Save System** | Uses Unity's PlayerPrefs system. |

---

## 📜 License
This project is licensed under the **MIT License**. You are free to use, modify, and distribute it in your projects.

---

### 🚀 Future Improvements
- 🔐 **Encryption module** for secured save files.
- ☁ **Cloud storage support** (Firebase, Google Drive, AWS).
- 📂 **Multiple storage backends** (SQL, NoSQL, Binary).
