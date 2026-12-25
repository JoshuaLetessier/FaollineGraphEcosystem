using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Changes the opacity of a UI Toolkit element's background color, and gives the authored style back for a
    /// negative opacity. Only the alpha changes.
    /// </summary>
    public static class ToolkitPanelOpacity
    {
        private sealed class Authored
        {
            public StyleColor Inline;
            public Color Color;
        }

        private sealed class Request
        {
            public float Opacity;
            public bool SkipInvisible;
        }

        private static readonly ConditionalWeakTable<VisualElement, Authored> Cache =
            new ConditionalWeakTable<VisualElement, Authored>();
        private static readonly ConditionalWeakTable<VisualElement, Request> Pending =
            new ConditionalWeakTable<VisualElement, Request>();

        /// <summary>Sets the background opacity of <paramref name="panel"/>, -1 for the authored one.</summary>
        /// <param name="panel">The element behind the text.</param>
        /// <param name="opacity">0 to 1, or negative for the authored opacity.</param>
        /// <param name="skipInvisible">Leave alone an element whose authored background is fully transparent.</param>
        public static void Apply(VisualElement panel, float opacity, bool skipInvisible = false)
        {
            if (panel == null) return;
            if (!Cache.TryGetValue(panel, out var authored))
            {
                if (opacity < 0f) { Pending.Remove(panel); return; }
                var inline = panel.style.backgroundColor;
                Color color;
                if (inline.keyword == StyleKeyword.Undefined)
                    color = inline.value;
                else if (panel.panel != null && !float.IsNaN(panel.layout.width))
                    color = panel.resolvedStyle.backgroundColor;
                else
                {
                    var request = Pending.GetValue(panel, _ => new Request());
                    request.Opacity = opacity;
                    request.SkipInvisible = skipInvisible;
                    panel.UnregisterCallback<GeometryChangedEvent>(OnLaidOut);
                    panel.RegisterCallback<GeometryChangedEvent>(OnLaidOut);
                    return;
                }
                if (skipInvisible && color.a <= 0f) return;
                authored = new Authored { Inline = inline, Color = color };
                Cache.Add(panel, authored);
            }

            var tinted = authored.Color;
            tinted.a = Mathf.Clamp01(opacity);
            panel.style.backgroundColor = opacity < 0f ? authored.Inline : new StyleColor(tinted);
        }

        private static void OnLaidOut(GeometryChangedEvent e)
        {
            var panel = (VisualElement)e.currentTarget;
            panel.UnregisterCallback<GeometryChangedEvent>(OnLaidOut);
            if (!Pending.TryGetValue(panel, out var request)) return;
            Pending.Remove(panel);
            Apply(panel, request.Opacity, request.SkipInvisible);
        }
    }
}
