using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Changes the opacity of a uGUI graphic, and gives the authored one back for a negative value. Only the alpha
    /// changes.
    /// </summary>
    public static class CanvasPanelOpacity
    {
        private static readonly ConditionalWeakTable<Graphic, StrongBox<float>> Cache =
            new ConditionalWeakTable<Graphic, StrongBox<float>>();

        /// <summary>Sets the opacity of <paramref name="panel"/>, -1 for the authored one.</summary>
        /// <param name="panel">The graphic behind the text.</param>
        /// <param name="opacity">0 to 1, or negative for the authored opacity.</param>
        /// <param name="skipInvisible">Leave alone a fully transparent graphic (a click catcher).</param>
        public static void Apply(Graphic panel, float opacity, bool skipInvisible = false)
        {
            if (panel == null) return;
            var color = panel.color;
            if (!Cache.TryGetValue(panel, out var authored))
            {
                if (opacity < 0f || (skipInvisible && color.a <= 0f)) return;
                authored = new StrongBox<float>(color.a);
                Cache.Add(panel, authored);
            }
            color.a = opacity < 0f ? authored.Value : Mathf.Clamp01(opacity);
            panel.color = color;
        }
    }
}
