using System.Collections.Generic;
using UnityEngine;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The group colours offered in a group's right-click "Color" menu: the neutral grey and the node type
    /// accents, so a group can echo the kind of nodes it holds.
    /// </summary>
    public static class GroupPalette
    {
        /// <summary>The default group colour (also what <see cref="GraphGroupData"/> starts with).</summary>
        public static readonly Color Neutral = new Color(0.15f, 0.15f, 0.15f, 0.4f);

        /// <summary>Name and colour, in menu order.</summary>
        public static readonly IReadOnlyList<(string name, Color color)> Colors = new List<(string, Color)>
        {
            ("Neutral", Neutral),
            ("Green", new Color32(0x4c, 0xaf, 0x6e, 0xff)),
            ("Teal", new Color32(0x36, 0xb8, 0xa8, 0xff)),
            ("Blue", new Color32(0x4a, 0xa3, 0xe8, 0xff)),
            ("Purple", new Color32(0xa0, 0x70, 0xe0, 0xff)),
            ("Amber", new Color32(0xe0, 0xa4, 0x3c, 0xff)),
            ("Red", new Color32(0xe0, 0x5c, 0x5c, 0xff)),
            ("Slate", new Color32(0x8a, 0x9b, 0xb3, 0xff)),
        };

        /// <summary>True for a colour without a visible hue (greys, the default): drawn as the plain grey box.</summary>
        public static bool IsNeutral(Color color)
        {
            Color.RGBToHSV(color, out _, out var s, out _);
            return s < 0.12f;
        }

        /// <summary>Same colour, ignoring tiny float differences.</summary>
        public static bool Same(Color a, Color b)
            => Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f && Mathf.Abs(a.a - b.a) < 0.01f;
    }
}
