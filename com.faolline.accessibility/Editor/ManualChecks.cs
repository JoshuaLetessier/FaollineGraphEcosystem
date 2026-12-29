using System.Collections.Generic;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The checks no tool can do.</summary>
    public static class ManualChecks
    {
        /// <summary>All of them.</summary>
        public static IReadOnlyList<ManualCheck> All => new[]
        {
            new ManualCheck("repeats", Tr.T("No moment asks for repeated presses without another way, or without being passed."), "XAG 107"),
            new ManualCheck("color", Tr.T("No information is given by colour alone."), "XAG 103"),
            new ManualCheck("flashes", Tr.T("No flashing that could trigger a seizure, or it can be turned off."), "Game Accessibility Guidelines, Basic"),
            new ManualCheck("contrast", Tr.T("Texts stay readable on every background they appear on."), "Game Accessibility Guidelines, Basic"),
            new ManualCheck("options", Tr.T("An options screen offers the accessibility settings."), "XAG 104"),
            new ManualCheck("captions-first", Tr.T("Captions and subtitles are on by default, or offered before the first sound."), "XAG 104"),
            new ManualCheck("volumes", Tr.T("Effects, speech and music have separate volumes."), "Game Accessibility Guidelines, Basic")
        };
    }
}
