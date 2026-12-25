using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Scales TextMeshPro texts from their authored size, and gives it back exactly at a scale of 1. The authored
    /// size is remembered once per text, whoever asks: a text is never scaled twice.
    /// </summary>
    public static class CanvasTextScale
    {
        private sealed class Authored
        {
            public float Size;
            public float Min;
            public float Max;
        }

        private static readonly ConditionalWeakTable<TMP_Text, Authored> Cache =
            new ConditionalWeakTable<TMP_Text, Authored>();

        /// <summary>Shows <paramref name="text"/> at <paramref name="scale"/> times its authored size. A text that
        /// sizes itself to its area gets its limits scaled.</summary>
        public static void Apply(TMP_Text text, float scale)
        {
            if (text == null) return;
            if (!Cache.TryGetValue(text, out var authored))
            {
                if (Mathf.Approximately(scale, 1f)) return;
                authored = new Authored { Size = text.fontSize, Min = text.fontSizeMin, Max = text.fontSizeMax };
                Cache.Add(text, authored);
            }
            if (text.enableAutoSizing)
            {
                text.fontSizeMin = authored.Min * scale;
                text.fontSizeMax = authored.Max * scale;
            }
            else text.fontSize = authored.Size * scale;
        }
    }
}
