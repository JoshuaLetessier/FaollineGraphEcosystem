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
            new ManualCheck("flashes-118", Tr.T("Nothing flashes more than three times a second over a large part of the screen (red flashes and stripes included), and other flashes can be turned off."), "XAG 118"),
            new ManualCheck("motion", Tr.T("Camera shake, bobbing, blur and moving backgrounds can be reduced or turned off."), "XAG 117"),
            new ManualCheck("contrast", Tr.T("Texts stay readable on every background they appear on, over images and the scene too, and important icons and meters stand out (in the game's own high contrast: 7:1)."), "XAG 102"),
            new ManualCheck("options", Tr.T("An options screen offers the accessibility settings."), "XAG 104"),
            new ManualCheck("captions-first", Tr.T("Captions and subtitles are on by default, or offered before the first sound."), "XAG 104"),
            new ManualCheck("volumes-105", Tr.T("Music, effects, ambience and speech have separate volumes, offered to the player."), "XAG 105")
        };
    }
}
