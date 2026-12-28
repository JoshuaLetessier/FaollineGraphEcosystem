using System.Collections.Generic;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The checks no tool can do.</summary>
    public static class ManualChecks
    {
        /// <summary>All of them.</summary>
        public static IReadOnlyList<ManualCheck> All { get; } = new[]
        {
            new ManualCheck("color", "No information is given by colour alone.", "XAG 103"),
            new ManualCheck("flashes", "No flashing that could trigger a seizure, or it can be turned off.", "Game Accessibility Guidelines, Basic"),
            new ManualCheck("contrast", "Texts stay readable on every background they appear on.", "Game Accessibility Guidelines, Basic"),
            new ManualCheck("options", "An options screen offers the accessibility settings.", "XAG 104"),
            new ManualCheck("captions-first", "Captions and subtitles are on by default, or offered before the first sound.", "XAG 104"),
            new ManualCheck("volumes", "Effects, speech and music have separate volumes.", "Game Accessibility Guidelines, Basic")
        };
    }
}
