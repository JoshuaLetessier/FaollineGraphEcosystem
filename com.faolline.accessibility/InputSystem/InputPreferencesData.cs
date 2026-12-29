using System;
using System.Collections.Generic;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Serializable copy of the player's input preferences, for the game's own save system (works with
    /// <c>JsonUtility</c>). Commands are named "map/action".
    /// </summary>
    [Serializable]
    public sealed class InputPreferencesData
    {
        /// <summary>A reassigned key.</summary>
        [Serializable]
        public sealed class Key
        {
            public string command;
            public int index;
            public string authored;
            public string path;
        }

        /// <summary>A hold mode other than the authored one.</summary>
        [Serializable]
        public sealed class Mode
        {
            public string command;
            public HoldMode mode;
        }

        /// <summary>Sensitivity and inversion of an analog command.</summary>
        [Serializable]
        public sealed class Analog
        {
            public string command;
            public float sensitivity = 1f;
            public bool invertX;
            public bool invertY;
        }

        /// <summary>A mode other than the authored one for a mashed command.</summary>
        [Serializable]
        public sealed class Repeat
        {
            public string command;
            public RepeatMode mode;
        }

        public List<Repeat> repeats = new List<Repeat>();
        public List<Key> keys = new List<Key>();
        public List<Mode> modes = new List<Mode>();
        public List<Analog> analogs = new List<Analog>();
    }
}
