using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility
{
    /// <summary>
    /// The ready-made display: put it on a <see cref="UIDocument"/> that has panel settings. Captions show toward the
    /// bottom, follow the text size and background opacity, and can be restyled with the classes below.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CaptionView : MonoBehaviour
    {
        /// <summary>USS class of one caption.</summary>
        public const string CaptionClass = "a11y-caption";

        private const float DefaultOpacity = 0.75f;

        [SerializeField, Min(0f), Tooltip("Distance from the bottom, so that captions stay above dialogue subtitles.")]
        private float bottom = 240f;
        [SerializeField, Min(8f)] private float fontSize = 26f;

        private readonly List<Label> _lines = new List<Label>();
        private VisualElement _box;

        private void LateUpdate()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root != null) Show(root, Captions.Current.Shown);
        }

        internal void Show(VisualElement root, IReadOnlyList<ShownCaption> captions)
        {
            if (_box == null || _box.parent != root)
            {
                _lines.Clear();
                _box = new VisualElement { pickingMode = PickingMode.Ignore };
                _box.style.position = Position.Absolute;
                _box.style.left = 0f;
                _box.style.right = 0f;
                _box.style.bottom = bottom;
                _box.style.alignItems = Align.Center;
                root.Add(_box);
            }
            var settings = ReadingSettings.Current;
            while (_lines.Count < captions.Count) _lines.Add(NewLine());
            for (int i = 0; i < _lines.Count; i++)
            {
                var label = _lines[i];
                bool used = i < captions.Count;
                label.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (!used) continue;
                label.text = Marked(captions[i]);
                label.style.fontSize = fontSize * settings.TextScale;
                float opacity = settings.BackgroundOpacity >= 0f ? settings.BackgroundOpacity : DefaultOpacity;
                // High contrast wins over the chosen opacity: captions show over any scene.
                label.style.backgroundColor = Backing(settings.HighContrast ? 1f : opacity);
            }
        }

        internal static string Marked(ShownCaption caption)
        {
            switch (caption.Direction)
            {
                case CaptionDirection.Left: return "◄  " + caption.Text;
                case CaptionDirection.Right: return caption.Text + "  ►";
                case CaptionDirection.Behind: return "▼  " + caption.Text + "  ▼";
                default: return caption.Text;
            }
        }

        private static Color Backing(float opacity) => new Color(0f, 0f, 0f, opacity);

        // The colours a line is given before any setting: what the audit judges.
        internal static void Colour(Label label)
        {
            label.style.color = Color.white;
            label.style.backgroundColor = Backing(DefaultOpacity);
        }

        private Label NewLine()
        {
            var label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(CaptionClass);
            label.style.color = Color.white;
            label.style.backgroundColor = Backing(DefaultOpacity);
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.paddingLeft = 8f;
            label.style.paddingRight = 8f;
            label.style.marginTop = 4f;
            _box.Add(label);
            return label;
        }
    }
}
