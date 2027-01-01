using UnityEngine;
using SaveSystem;
using SaveSystem.SSPlayerPrefs;

namespace SaveSystem.SSPlayerPrefs.Samples.BasicUsage
{
    [System.Serializable]
    public class GameSettings
    {
        public float Volume;
        public bool Fullscreen;
    }

    /// <summary>
    /// Minimal end-to-end example of SaveManager&lt;T&gt; with the PlayerPrefs backend.
    /// Attach this to any GameObject and press Play.
    /// </summary>
    public class PlayerPrefsUsageExample : MonoBehaviour
    {
        private SaveManager<GameSettings> _settingsManager;

        private void Start()
        {
            // WithPlayerPrefs() registers a PlayerPrefsSaveSystem<GameSettings> for you -
            // equivalent to manager.Register(new PlayerPrefsSaveSystem<GameSettings>()).
            _settingsManager = new SaveManager<GameSettings>().WithPlayerPrefs();

            var settings = new GameSettings { Volume = 0.8f, Fullscreen = true };
            _settingsManager.Save("game_settings", settings);
            Debug.Log("Saved settings to PlayerPrefs.");

            if (_settingsManager.Exists("game_settings"))
            {
                var result = _settingsManager.Load("game_settings");
                if (result.TryGet<PlayerPrefsSaveSystem<GameSettings>>(out var loaded))
                {
                    Debug.Log($"Loaded: Volume={loaded.Volume}, Fullscreen={loaded.Fullscreen}");
                }
            }

            // Cleans up after itself so running this sample repeatedly doesn't leave data behind.
            _settingsManager.Delete("game_settings");
        }
    }
}
