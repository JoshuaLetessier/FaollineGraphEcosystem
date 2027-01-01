using System;

namespace Faolline.Save
{
    namespace Json
    {
        /// <summary>
        /// Optional, lightweight info about a save slot - enough to render a "Load Game" menu
        /// entry without deserializing the full T payload. Only <see cref="SavedAtUtc"/> is
        /// filled in automatically; <see cref="SlotName"/> and <see cref="PlaytimeSeconds"/> are
        /// game-specific and must be supplied by the caller.
        /// </summary>
        [Serializable]
        public class SaveMetadata
        {
            public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
            public string SlotName { get; set; }
            public double? PlaytimeSeconds { get; set; }
        }
    }
}
