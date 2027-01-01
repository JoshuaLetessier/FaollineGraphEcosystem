using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace Faolline.Graph.GameFlow.Editor
{
    /// <summary>
    /// The scene loader of an editor Run "à sec" (outside Play): nothing is loaded — a load or unload is recorded in
    /// the flow's context (<see cref="GameFlowContext.LoadedScenes"/>, as the driver would once the scene is there)
    /// and reported, so the flow's logic runs without any scene.
    /// </summary>
    public sealed class DryRunSceneLoader : ISimulatedSceneLoader, ISceneUnloader
    {
        private readonly GameFlowContext _context;
        private readonly List<string> _log = new List<string>();

        /// <summary>Raised for each simulated load / unload ("Load Tavern (Single)").</summary>
        public event Action<string> Changed;

        /// <summary>Every simulated load / unload so far, oldest first.</summary>
        public IReadOnlyList<string> Log => _log;

        public DryRunSceneLoader(GameFlowContext context) => _context = context;

        public void LoadScene(string sceneName, LoadSceneMode mode)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            if (mode == LoadSceneMode.Single && _context != null)
                foreach (var loaded in new List<string>(_context.LoadedScenes))
                    _context.MarkSceneUnloaded(loaded);   // a Single load replaces every scene
            _context?.MarkSceneLoaded(sceneName);
            Record($"Load {sceneName}" + (mode == LoadSceneMode.Additive ? " (additive)" : string.Empty));
        }

        public void UnloadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            _context?.MarkSceneUnloaded(sceneName);
            Record($"Unload {sceneName}");
        }

        private void Record(string line)
        {
            _log.Add(line);
            Changed?.Invoke(line);
        }
    }
}
