using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// The contrast findings of one check: one per text, with the worst case seen. Canvas and interface documents
    /// judge and word them alike.
    /// </summary>
    internal sealed class ContrastFindings
    {
        private struct Found
        {
            public float Ratio, Minimum;
            public string Made, Named;
        }

        private readonly ContrastVerdict _wanted;
        private readonly Dictionary<(string path, string place), Found> _found =
            new Dictionary<(string path, string place), Found>();

        public ContrastFindings(ContrastVerdict wanted) => _wanted = wanted;

        /// <summary>The ratio a text needs: 3 when large or disabled, 4.5 otherwise.</summary>
        public static float Minimum(float bodyPixels, bool disabled, AuditScreen screen, float dpi)
            => disabled || bodyPixels >= AuditScreens.Minimum(screen, dpi) * 2f - 0.5f ? 3f : 4.5f;

        /// <summary>The verdict on a colour. An outline wide enough to count is passed; it is part of the letters.</summary>
        public static ContrastVerdict Judge(ContrastBackdrop backdrop, Color text, Color? outline, float minimum,
            out float ratio)
        {
            var (worst, best) = backdrop.Against(text);
            ratio = best;
            if (worst >= minimum) return ContrastVerdict.Passes;
            // An outline is one more layer behind the letters, as see-through as it is.
            if (outline.HasValue && backdrop.With(outline.Value).Against(text).worst >= minimum) return ContrastVerdict.Passes;
            return best < minimum ? ContrastVerdict.TooLow : ContrastVerdict.ToCheck;
        }

        /// <param name="named">The colour judged when it is one of several a text can take, or null.</param>
        public void Add(string path, string place, string made, string named, ContrastBackdrop backdrop, Color text,
            Color? outline, float minimum)
        {
            // A text hidden at first is judged as it will look once shown.
            if (text.a <= 0f) text.a = 1f;
            if (Judge(backdrop, text, outline, minimum, out var ratio) != _wanted) return;
            var key = (path, named == null ? place : $"{place} ({named})");
            if (!_found.TryGetValue(key, out var known) || ratio < known.Ratio)
                _found[key] = new Found { Ratio = ratio, Minimum = minimum, Made = made, Named = named };
        }

        public void AddTo(List<AuditFinding> findings)
        {
            foreach (var pair in _found)
            {
                var (path, place) = pair.Key;
                var found = pair.Value;
                var shown = found.Named == null ? SmallDocumentTextCheck.Shown(place, found.Made) : place;
                // Rounded down: a ratio that fails must not read as the minimum.
                var ratio = (Mathf.Floor(found.Ratio * 10f) / 10f).ToString(CultureInfo.InvariantCulture);
                var minimum = found.Minimum.ToString(CultureInfo.InvariantCulture);
                findings.Add(_wanted == ContrastVerdict.TooLow
                    ? new AuditFinding(path,
                        new Phrase(
                            Tr.P("The text '{0}' has a contrast of {1}:1, under the {2}:1 minimum.", place, ratio, minimum).English,
                            Tr.F("The text '{0}' has a contrast of {1}:1, under the {2}:1 minimum.", shown, ratio, minimum)),
                        Tr.T("Change its colour, or the colour behind it."), place)
                    : new AuditFinding(path,
                        new Phrase(
                            Tr.P("The text '{0}' may be under {1}:1, depending on what is behind the interface.", place, minimum).English,
                            Tr.F("The text '{0}' may be under {1}:1, depending on what is behind the interface.", shown, minimum)),
                        Tr.T("Put an opaque enough panel or an outline behind it, or set it aside once checked on the real background."),
                        place));
            }
        }
    }
}
