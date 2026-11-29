using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>The built-in node icons (stroke-drawn, so they stay sharp at every zoom level).</summary>
    public enum GraphIcon
    {
        None,
        Play,
        Flag,
        Pause,
        Lines,
        Branch,
        Layers,
        Message,
        List,
        Target,
        Link,
        Bolt,
        Clock,
        Check,
        External
    }

    /// <summary>
    /// Draws a <see cref="GraphIcon"/> with <see cref="Painter2D"/>, in <see cref="Tint"/>. The icons are authored on a
    /// 24×24 grid and scaled to the element's size.
    /// </summary>
    public sealed class GraphIconElement : VisualElement
    {
        private GraphIcon _icon;
        private Color _tint = Color.white;

        public GraphIconElement(GraphIcon icon, float size = 14f)
        {
            _icon = icon;
            pickingMode = PickingMode.Ignore;
            AddToClassList("fg-icon");
            style.width = size;
            style.height = size;
            style.flexShrink = 0f;
            generateVisualContent += Draw;
        }

        /// <summary>The icon drawn.</summary>
        public GraphIcon Icon
        {
            get => _icon;
            set { _icon = value; MarkDirtyRepaint(); }
        }

        /// <summary>The stroke colour.</summary>
        public Color Tint
        {
            get => _tint;
            set { _tint = value; MarkDirtyRepaint(); }
        }

        private void Draw(MeshGenerationContext ctx)
        {
            if (_icon == GraphIcon.None) return;
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height) / 24f;
            if (s <= 0f) return;
            Vector2 P(float x, float y) => new Vector2(r.x + x * s, r.y + y * s);

            var p = ctx.painter2D;
            p.strokeColor = _tint;
            p.fillColor = _tint;
            p.lineWidth = Mathf.Max(1f, 2.2f * s);
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            void Poly(bool close, params Vector2[] pts)
            {
                p.BeginPath();
                p.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
                if (close) p.ClosePath();
                p.Stroke();
            }

            void Circle(float x, float y, float radius, bool fill = false)
            {
                p.BeginPath();
                p.Arc(P(x, y), radius * s, Angle.Degrees(0f), Angle.Degrees(360f));
                p.ClosePath();
                if (fill) p.Fill(); else p.Stroke();
            }

            switch (_icon)
            {
                case GraphIcon.Play:
                    Poly(true, P(6, 4), P(19, 12), P(6, 20));
                    break;
                case GraphIcon.Flag:
                    Poly(false, P(5, 21), P(5, 4), P(16, 4), P(14, 8), P(16, 12), P(5, 12));
                    break;
                case GraphIcon.Pause:
                    Poly(false, P(8, 5), P(8, 19));
                    Poly(false, P(16, 5), P(16, 19));
                    break;
                case GraphIcon.Lines:
                    Poly(false, P(4, 6), P(20, 6));
                    Poly(false, P(4, 12), P(20, 12));
                    Poly(false, P(4, 18), P(14, 18));
                    break;
                case GraphIcon.Branch:
                    Poly(false, P(6, 3), P(6, 21));
                    p.BeginPath();
                    p.MoveTo(P(6, 9));
                    p.LineTo(P(12, 9));
                    p.BezierCurveTo(P(16, 9), P(18, 11), P(18, 15));
                    p.LineTo(P(18, 21));
                    p.Stroke();
                    Poly(false, P(15, 18), P(18, 21), P(21, 18));
                    break;
                case GraphIcon.Layers:
                    Poly(true, P(12, 2), P(22, 7), P(12, 12), P(2, 7));
                    Poly(false, P(2, 12), P(12, 17), P(22, 12));
                    Poly(false, P(2, 17), P(12, 22), P(22, 17));
                    break;
                case GraphIcon.Message:
                    Poly(true, P(4, 4), P(20, 4), P(20, 16), P(8, 16), P(4, 20));
                    break;
                case GraphIcon.List:
                    Poly(false, P(9, 6), P(21, 6));
                    Poly(false, P(9, 12), P(21, 12));
                    Poly(false, P(9, 18), P(21, 18));
                    Circle(4, 6, 1.3f, fill: true);
                    Circle(4, 12, 1.3f, fill: true);
                    Circle(4, 18, 1.3f, fill: true);
                    break;
                case GraphIcon.Target:
                    Circle(12, 12, 9f);
                    Circle(12, 12, 5f);
                    Circle(12, 12, 1.2f, fill: true);
                    break;
                case GraphIcon.Link:
                    p.BeginPath();
                    p.Arc(P(8, 16), 4.5f * s, Angle.Degrees(-45f), Angle.Degrees(135f), ArcDirection.CounterClockwise);
                    p.Stroke();
                    p.BeginPath();
                    p.Arc(P(16, 8), 4.5f * s, Angle.Degrees(135f), Angle.Degrees(315f), ArcDirection.CounterClockwise);
                    p.Stroke();
                    Poly(false, P(9, 15), P(15, 9));
                    break;
                case GraphIcon.Bolt:
                    Poly(true, P(13, 2), P(3, 14), P(12, 14), P(11, 22), P(21, 10), P(12, 10));
                    break;
                case GraphIcon.Clock:
                    Circle(12, 12, 9f);
                    Poly(false, P(12, 7), P(12, 12), P(15, 14));
                    break;
                case GraphIcon.Check:
                    Poly(false, P(20, 6), P(9, 17), P(4, 12));
                    break;
                case GraphIcon.External:
                    Poly(false, P(14, 3), P(21, 3), P(21, 10));
                    Poly(false, P(10, 14), P(21, 3));
                    Poly(false, P(21, 14), P(21, 21), P(3, 21), P(3, 3), P(10, 3));
                    break;
            }
        }
    }
}
