using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The contrast ratio of WCAG 2, from 1 (same colour) to 21 (black on white). Alpha is not looked at.</summary>
    public static class ContrastRatio
    {
        /// <summary>The ratio between two opaque colours.</summary>
        public static float Of(Color first, Color second)
        {
            float a = Luminance(first), b = Luminance(second);
            return (Mathf.Max(a, b) + 0.05f) / (Mathf.Min(a, b) + 0.05f);
        }

        /// <summary>The relative luminance of an sRGB colour, 0 to 1.</summary>
        public static float Luminance(Color color)
            => 0.2126f * Linear(color.r) + 0.7152f * Linear(color.g) + 0.0722f * Linear(color.b);

        private static float Linear(float channel)
            => channel <= 0.04045f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
    }
}
