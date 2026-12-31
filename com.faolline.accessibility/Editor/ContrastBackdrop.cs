using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// What is behind a text: at first anything (the scene, another interface), then the plain layers added over it,
    /// back to front. The colours are kept for a sample of what "anything" can be.
    /// </summary>
    public sealed class ContrastBackdrop
    {
        private static readonly Color[] Anything = Samples();
        private readonly Color[] _colors = (Color[])Anything.Clone();

        /// <summary>A plain layer, as see-through as its alpha.</summary>
        public void Add(Color layer)
        {
            var alpha = Mathf.Clamp01(layer.a);
            if (alpha <= 0f) return;
            for (int i = 0; i < _colors.Length; i++) _colors[i] = Over(layer, _colors[i], alpha);
        }

        /// <summary>The same backdrop with one more layer.</summary>
        public ContrastBackdrop With(Color layer)
        {
            var more = new ContrastBackdrop();
            _colors.CopyTo(more._colors, 0);
            more.Add(layer);
            return more;
        }

        /// <summary>A layer whose colours cannot be known: an image, a video.</summary>
        public void Unknown() => Anything.CopyTo(_colors, 0);

        /// <summary>The lowest and highest ratio <paramref name="text"/> can have here.</summary>
        public (float worst, float best) Against(Color text)
        {
            float worst = float.MaxValue, best = 0f, darkest = float.MaxValue, lightest = 0f;
            var alpha = Mathf.Clamp01(text.a);
            foreach (var background in _colors)
            {
                var ratio = ContrastRatio.Of(Over(text, background, alpha), background);
                worst = Mathf.Min(worst, ratio);
                best = Mathf.Max(best, ratio);
                var luminance = ContrastRatio.Luminance(background);
                darkest = Mathf.Min(darkest, luminance);
                lightest = Mathf.Max(lightest, luminance);
            }
            // Between two samples, a background may be exactly as light as the text.
            var own = ContrastRatio.Luminance(text);
            if (alpha >= 1f && own >= darkest && own <= lightest) worst = 1f;
            return (worst, best);
        }

        private static Color Over(Color top, Color under, float alpha)
            => new Color(Mathf.Lerp(under.r, top.r, alpha), Mathf.Lerp(under.g, top.g, alpha), Mathf.Lerp(under.b, top.b, alpha), 1f);

        private static Color[] Samples()
        {
            var samples = new List<Color>();
            for (int i = 0; i <= 64; i++) samples.Add(new Color(i / 64f, i / 64f, i / 64f));
            samples.AddRange(new[] { Color.red, Color.green, Color.blue, Color.cyan, Color.magenta, new Color(1f, 1f, 0f) });
            return samples.ToArray();
        }
    }
}
