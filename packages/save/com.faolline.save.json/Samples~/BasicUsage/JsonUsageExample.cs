using UnityEngine;
using Faolline.Save;
using Faolline.Save.Json;

namespace Faolline.Save.Json.Samples.BasicUsage
{
    [System.Serializable]
    public class PlayerProgress
    {
        public int Level;
        public int Score;
    }

    /// <summary>
    /// Minimal end-to-end example of SaveManager&lt;T&gt; with the JSON backend.
    /// Attach this to any GameObject and press Play.
    /// </summary>
    public class JsonUsageExample : MonoBehaviour
    {
        private SaveManager<PlayerProgress> _progressManager;

        private void Start()
        {
            // WithJson() registers a JsonSaveSystem<PlayerProgress> for you - equivalent to
            // manager.Register(new JsonSaveSystem<PlayerProgress>()).
            _progressManager = new SaveManager<PlayerProgress>().WithJson();

            var progress = new PlayerProgress { Level = 5, Score = 12345 };
            _progressManager.Save("player_progress", progress);
            Debug.Log("Saved progress to JSON.");

            if (_progressManager.Exists("player_progress"))
            {
                var result = _progressManager.Load("player_progress");
                if (result.TryGet<JsonSaveSystem<PlayerProgress>>(out var loaded))
                {
                    Debug.Log($"Loaded: Level={loaded.Level}, Score={loaded.Score}");
                }
            }

            Debug.Log($"Known save slots: {string.Join(", ", _progressManager.GetAllKeys())}");

            // Cleans up after itself so running this sample repeatedly doesn't leave files behind.
            _progressManager.Delete("player_progress");
        }
    }
}
