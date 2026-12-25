using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Faolline.GraphDialogue.UI
{
    /// <summary>Scales TextMeshPro texts from their authored size, and gives it back exactly at a scale of 1.</summary>
    internal sealed class CanvasTextScale
    {
        // x = size, y = auto-sizing minimum, z = auto-sizing maximum.
        private readonly Dictionary<TMP_Text, Vector3> _authored = new Dictionary<TMP_Text, Vector3>();

        internal void Apply(TMP_Text text, float scale)
        {
            if (text == null) return;
            if (!_authored.TryGetValue(text, out var authored))
            {
                if (Mathf.Approximately(scale, 1f)) return;
                authored = new Vector3(text.fontSize, text.fontSizeMin, text.fontSizeMax);
                _authored.Add(text, authored);
            }
            if (text.enableAutoSizing)
            {
                text.fontSizeMin = authored.y * scale;
                text.fontSizeMax = authored.z * scale;
            }
            else text.fontSize = authored.x * scale;
        }

        internal void Clear() => _authored.Clear();
    }
}
