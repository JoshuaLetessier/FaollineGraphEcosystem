using Faolline.GraphLogging.Editor;
using System;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Abstract base for the visual representation of a <see cref="BaseNodeData"/>.
    /// Implement <see cref="OnBuildView"/> to populate the node content area.
    /// Override <see cref="HasColorOverride"/> and <see cref="ColorOverride"/> to apply a
    /// custom node background color.
    /// The title bar is editable inline (double-click) and persisted to
    /// <see cref="BaseNodeData.Title"/>; an empty title falls back to the subclass's type label.
    /// </summary>
    public abstract partial class BaseNodeView : Node
    {
        private static readonly string UssName = "BaseNodeView";

        /// <summary>The data object this view represents. Null until Initialize is called.</summary>
        public BaseNodeData NodeData { get; protected set; }

        /// <summary>
        /// Raised after the title is edited inline. Hosts (the graph view) subscribe to mark the
        /// graph dirty so the change persists.
        /// </summary>
        public event Action TitleChanged;

        // The type label set by the subclass constructor (e.g. "Line", "Statement"); used when
        // BaseNodeData.Title is empty. Captured at Initialize time.
        private string _defaultTitle;
        private Label _titleLabel;
        private TextField _titleEditor;

        // The live-run status currently painted on this node (None = cleared). Drives the pulse (only Running
        // pulses) and lets the cursor layer cheaply skip unchanged nodes.
        private GraphRunNodeStatus _runStatus = GraphRunNodeStatus.None;

        /// <summary>The live-run status currently shown on this node (<see cref="GraphRunNodeStatus.None"/> if clear).</summary>
        public GraphRunNodeStatus RunStatus => _runStatus;

        /// <summary>
        /// Paints (or clears) the live-run state on this node — a colored border showing its role in a graph
        /// running in Play, the way the Animator window highlights state: the live cursor, the visited trail,
        /// sub-graph parents, reactive Locked/Available/Completed. Pass <see cref="GraphRunNodeStatus.None"/> to
        /// clear. Purely visual (editor-only); never touches the data.
        /// </summary>
        public void SetRunCursor(GraphRunNodeStatus status)
        {
            // GraphView's Node draws its visible (rounded) border on the inner "#node-border" element, not on
            // the root — styling the root shows nothing. Target that element, falling back to the root.
            var border = this.Q("node-border") ?? (VisualElement)this;
            _runStatus = status;
            UpdateRunBadge(status);

            if (status == GraphRunNodeStatus.None)
            {
                border.style.borderTopColor = StyleKeyword.Null;
                border.style.borderRightColor = StyleKeyword.Null;
                border.style.borderBottomColor = StyleKeyword.Null;
                border.style.borderLeftColor = StyleKeyword.Null;
                border.style.borderTopWidth = StyleKeyword.Null;
                border.style.borderRightWidth = StyleKeyword.Null;
                border.style.borderBottomWidth = StyleKeyword.Null;
                border.style.borderLeftWidth = StyleKeyword.Null;
                ApplyNodeColor();   // a pill's / a dashed node's own border comes back
                return;
            }

            ApplyBorder(border, RunCursorColors.For(status), RunCursorColors.WidthFor(status));
        }

        /// <summary>
        /// Animates the border of a pulsing node (the live cursor — Running — or a parked node — Waiting),
        /// called each tick by the canvas pulser with <paramref name="k"/> in 0..1. No-op for any other status
        /// (they stay static).
        /// </summary>
        public void PulseRunCursor(float k)
        {
            if (!RunCursorColors.TryPulse(_runStatus, out var dim, out var bright)) return;
            var border = this.Q("node-border") ?? (VisualElement)this;
            var c = Color.Lerp(dim, bright, k);
            border.style.borderTopColor = c;
            border.style.borderRightColor = c;
            border.style.borderBottomColor = c;
            border.style.borderLeftColor = c;
        }

        private static void ApplyBorder(VisualElement border, Color c, float w)
        {
            border.style.borderTopColor = c;
            border.style.borderRightColor = c;
            border.style.borderBottomColor = c;
            border.style.borderLeftColor = c;
            border.style.borderTopWidth = w;
            border.style.borderRightWidth = w;
            border.style.borderBottomWidth = w;
            border.style.borderLeftWidth = w;
        }

        /// <summary>
        /// When <c>true</c>, <see cref="ColorOverride"/> is used as the node background color.
        /// Default: <c>false</c>.
        /// </summary>
        protected virtual bool HasColorOverride => false;

        /// <summary>
        /// The background color applied when <see cref="HasColorOverride"/> is <c>true</c>.
        /// Default: <c>Color.gray</c>.
        /// </summary>
        protected virtual Color ColorOverride => Color.gray;

        /// <summary>
        /// Resolves the node background color using the four-step chain:
        /// inspector instance override → code override → lib type color → graphcore default grey.
        /// </summary>
        public Color ResolveColor()
        {
            if (HasChosenInstanceColor(NodeData))
                return NodeData.NodeColor;

            if (HasColorOverride)
                return ColorOverride;

            if (NodeData != null && NodeData.NodeType != null && NodeTypeColorRegistry.TryGet(NodeData.NodeType, out var registeredColor))
                return registeredColor;

            if (NodeData != null && NodeTypeStyleRegistry.TryGet(NodeData.NodeType, out var typeStyle))
                return typeStyle.Accent;

            return GraphCoreDefaults.NodeGrey;
        }

        /// <summary>Header fill of a "Line" header (and of an unstyled node in "Band" mode).</summary>
        public static readonly Color NeutralHeader = new Color(0.196f, 0.196f, 0.196f);

        /// <summary>
        /// The header colours of this node: <paramref name="band"/> (the header fill in band mode) and
        /// <paramref name="line"/> (header top line, icon, pill border). A colour set on the node or in code, or a
        /// <see cref="NodeTypeColorRegistry"/> colour, is taken as the fill (its line a lighter tint); otherwise the
        /// type's <see cref="NodeTypeStyle"/>; otherwise neutral.
        /// </summary>
        public void ResolveHeaderColors(out Color band, out Color line)
        {
            if (TryResolveColorOverride(out var chosen))
            {
                chosen.a = 1f;   // the default Color / the picker often leave alpha at 0: a chosen colour shows
                band = chosen;
                line = NodeTypeStyleRegistry.Lighten(chosen);
                return;
            }
            if (NodeData != null && NodeTypeStyleRegistry.TryGet(NodeData.NodeType, out var typeStyle))
            {
                band = typeStyle.ResolvedBand;
                line = typeStyle.Accent;
                return;
            }
            band = NeutralHeader;
            line = GraphCoreDefaults.NodeGrey;
        }

        /// <summary>The registered style of this node's type, or null.</summary>
        public NodeTypeStyle TypeStyle =>
            NodeData != null && NodeTypeStyleRegistry.TryGet(NodeData.NodeType, out var s) ? s : null;

        /// <summary>The header icon (null when the type has none).</summary>
        public GraphIconElement HeaderIcon => _icon;

        /// <summary>The small capitals type tag in the header (null for pills and untagged types).</summary>
        public Label HeaderTag => _tag;

        /// <summary>
        /// Called during construction after the base node chrome is built.
        /// Add custom UI elements (labels, fields, ports) here.
        /// </summary>
        protected abstract void OnBuildView();

        /// <summary>
        /// Initializes the view with the given node data. Call from subclass constructors.
        /// </summary>
        protected void Initialize(BaseNodeData nodeData)
        {
            NodeData = nodeData;
            _defaultTitle = title; // type label set by the subclass ctor before Initialize
            LoadStyleSheet();
            OnBuildView();
            BuildIdentity();
            RefreshContent();
            ApplyNodeColor();
            SetupEditableTitle();
            ApplyTitleFromData();

            // GraphView resets inline styles on every layout pass after a drag, erasing the color.
            // Re-apply after each geometry change (fires post-layout, low frequency during drag).
            RegisterCallback<GeometryChangedEvent>(_ => ApplyNodeColor());

            // Band / Line header preference: repaint when it changes while this node is on screen.
            RegisterCallback<AttachToPanelEvent>(_ => GraphEditorPrefs.NodeHeaderStyleChanged += ApplyNodeColor);
            RegisterCallback<DetachFromPanelEvent>(_ => GraphEditorPrefs.NodeHeaderStyleChanged -= ApplyNodeColor);

            // Double-click → open the linked graph. Caught on the way DOWN (trickle) and on the pointer event: a
            // MouseDownEvent handler on a GraphView node never saw a double-click (the compatibility mouse event
            // did not reach it), so the click is taken before GraphView's own manipulators can consume it.
            if (OpensLinkedGraph)
            {
                RegisterCallback<PointerDownEvent>(e => OnLinkedGraphDoubleClick(e, e.button, e.clickCount), TrickleDown.TrickleDown);
                RegisterCallback<MouseDownEvent>(e => OnLinkedGraphDoubleClick(e, e.button, e.clickCount), TrickleDown.TrickleDown);
            }
        }

        // ── Linked graph (SubGraph / GraphLink) ─────────────────────────────────

        /// <summary>
        /// True for a node that points at another graph (a SubGraph, a GraphLink): a double-click anywhere on it, or
        /// its right-click "Open …" item, opens <see cref="LinkedGraph"/> — in the Graph Editor window, the same tab
        /// descends into it. Default false.
        /// </summary>
        protected virtual bool OpensLinkedGraph => false;

        /// <summary>The graph this node opens (see <see cref="OpensLinkedGraph"/>); null when unset.</summary>
        protected virtual BaseGraph LinkedGraph => null;

        private double _lastLinkedOpenAt = -1d;

        /// <summary>Opens <see cref="LinkedGraph"/> through the hosting canvas (or the registry when there is none).</summary>
        public void OpenLinkedGraph()
        {
            var canvas = GetFirstAncestorOfType<BaseGraphView>();
            if (canvas != null) canvas.OpenLinkedGraph(LinkedGraph);
            else GraphEditorWindowRegistry.Open(LinkedGraph);
        }

        private void OnLinkedGraphDoubleClick(EventBase evt, int button, int clickCount)
        {
            if (button != 0 || clickCount != 2) return;
            evt.StopPropagation();
            // The pointer event and its compatibility mouse event are the same click: open once.
            var now = EditorApplication.timeSinceStartup;
            if (now - _lastLinkedOpenAt < 0.3d) return;
            _lastLinkedOpenAt = now;
            OpenLinkedGraph();
        }

        // ── Inline title editing ────────────────────────────────────────────────

        /// <summary>
        /// Adds a "Rename" entry to the node's right-click menu (more reliable than double-click) and
        /// lets subclasses extend the menu via <see cref="OnBuildContextualMenu"/>.
        /// </summary>
        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            if (_titleEditor != null)
            {
                evt.menu.AppendAction(Tr.T("Rename"), _ => BeginTitleEdit());
                evt.menu.AppendSeparator();
            }
            if (OpensLinkedGraph)
            {
                var target = LinkedGraph;
                evt.menu.AppendAction(target != null ? Tr.F("Open \"{0}\"", target.name) : Tr.T("Open (no target graph)"),
                    _ => OpenLinkedGraph(),
                    target != null ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
                evt.menu.AppendSeparator();
            }
            OnBuildContextualMenu(evt);
            base.BuildContextualMenu(evt);
        }

        /// <summary>Override to append node-specific items to the right-click menu. Default is a no-op.</summary>
        protected virtual void OnBuildContextualMenu(ContextualMenuPopulateEvent evt) { }

        /// <summary>Shows <see cref="BaseNodeData.Title"/> on the title bar, or the type label when empty.</summary>
        private void ApplyTitleFromData()
        {
            title = (NodeData != null && !string.IsNullOrEmpty(NodeData.Title)) ? NodeData.Title : _defaultTitle;
        }

        private void SetupEditableTitle()
        {
            _titleLabel = this.Q<Label>("title-label");
            if (_titleLabel == null) return;

            _titleEditor = new TextField { isDelayed = true };
            _titleEditor.style.display = DisplayStyle.None;
            _titleEditor.style.flexGrow = 1;
            _titleLabel.parent.Insert(_titleLabel.parent.IndexOf(_titleLabel), _titleEditor);

            _titleLabel.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.button == 0 && evt.clickCount == 2)
                {
                    BeginTitleEdit();
                    evt.StopImmediatePropagation();
                }
            });

            _titleEditor.RegisterCallback<FocusOutEvent>(_ => EndTitleEdit());
            _titleEditor.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    EndTitleEdit();
                    evt.StopPropagation();
                }
                else if (evt.keyCode == KeyCode.Escape)
                {
                    CloseTitleEditor();
                    evt.StopPropagation();
                }
            });
        }

        private void BeginTitleEdit()
        {
            if (_titleEditor == null) return;
            _titleEditor.SetValueWithoutNotify(NodeData?.Title ?? string.Empty);
            _titleLabel.style.display = DisplayStyle.None;
            _titleEditor.style.display = DisplayStyle.Flex;
            _titleEditor.Focus();
            _titleEditor.SelectAll();
        }

        private void EndTitleEdit()
        {
            if (_titleEditor == null || _titleEditor.style.display == DisplayStyle.None) return;

            var newTitle = (_titleEditor.value ?? string.Empty).Trim();
            CloseTitleEditor();

            var current = NodeData?.Title ?? string.Empty;
            if (NodeData != null && newTitle != current)
            {
                NodeData.Title = newTitle;
                ApplyTitleFromData();
                TitleChanged?.Invoke();
            }
        }

        private void CloseTitleEditor()
        {
            if (_titleEditor == null) return;
            _titleEditor.style.display = DisplayStyle.None;
            if (_titleLabel != null) _titleLabel.style.display = DisplayStyle.Flex;
        }

        private void LoadStyleSheet()
        {
            var guids = AssetDatabase.FindAssets($"{UssName} t:StyleSheet");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith($"{UssName}.uss"))
                {
                    var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
                    if (styleSheet != null)
                    {
                        styleSheets.Add(styleSheet);
                        break;
                    }
                }
            }
        }

        public void RefreshColor()
        {
            ApplyNodeColor();
        }

        /// <summary>
        /// Returns true and the resolved color when this node has an explicit color (instance
        /// override → code override → registered lib type color). Returns false when only the
        /// graphcore default would apply — so the canvas keeps its USS default instead of being
        /// tinted grey. This is the "is there a real color to show" half of <see cref="ResolveColor"/>.
        /// </summary>
        public bool TryResolveColorOverride(out Color color)
        {
            if (HasChosenInstanceColor(NodeData))              { color = NodeData.NodeColor; return true; }
            if (HasColorOverride)                              { color = ColorOverride;       return true; }
            if (NodeData != null && NodeData.NodeType != null && NodeTypeColorRegistry.TryGet(NodeData.NodeType, out color)) return true;
            color = default;
            return false;
        }

        /// <summary>
        /// True when the node carries a colour chosen for it: the override is on AND the colour is not the field's
        /// empty default (0,0,0,0). An override left on with that default — what merely selecting a node used to
        /// store, through the inspector — means "nothing chosen", so the node keeps its type's colour.
        /// </summary>
        public static bool HasChosenInstanceColor(BaseNodeData data)
        {
            if (data == null || !data.HasColorOverride) return false;
            var c = data.NodeColor;
            return c.r != 0f || c.g != 0f || c.b != 0f || c.a != 0f;
        }

        // ── Type identity (header colour, icon, tag, shape) ─────────────────────

        private GraphIconElement _icon;
        private Label _tag;
        private VisualElement _dashOverlay;
        private bool _isPill;

        /// <summary>
        /// One-time structure from the type's <see cref="NodeTypeStyle"/>: classes, the header icon and tag, a pill's
        /// ports moved into its header, the "in" / "out" port labels hidden (the dot is enough; a named port — a
        /// choice — keeps its label), a dashed border overlay. Colours are applied by <see cref="ApplyNodeColor"/>.
        /// </summary>
        private void BuildIdentity()
        {
            var typeStyle = TypeStyle;
            AddToClassList("fg-node");
            _isPill = typeStyle != null && typeStyle.Shape == NodeShape.Pill;
            AddToClassList(_isPill ? "fg-node--pill" : "fg-node--card");

            foreach (var port in this.Query<Port>().ToList())
            {
                if (port.portName != "in" && port.portName != "out") continue;
                port.AddToClassList("fg-port--unnamed");
                var label = port.Q<Label>("type");
                if (label != null) label.style.display = DisplayStyle.None;
            }

            var header = titleContainer;
            if (header == null) return;
            var titleLabel = header.Q<Label>("title-label");

            _icon = new GraphIconElement(typeStyle?.Icon ?? GraphIcon.None) { name = "fg-node-icon" };
            if (_icon.Icon == GraphIcon.None) _icon.style.display = DisplayStyle.None;
            header.Insert(titleLabel != null ? header.IndexOf(titleLabel) : 0, _icon);

            if (_isPill)
            {
                // Header only. Nothing is reparented — GraphView's RefreshPorts puts port containers back into
                // #top (and drops empty ones) — the body is laid over the header instead (USS .fg-node--pill), its
                // port row spread to both ends, and made click-through so the header stays draggable.
                if (titleButtonContainer != null) titleButtonContainer.style.display = DisplayStyle.None;
                var contents = this.Q("contents");
                if (contents != null) contents.pickingMode = PickingMode.Ignore;
                var top = this.Q("top");
                if (top != null) top.pickingMode = PickingMode.Ignore;
                inputContainer.pickingMode = PickingMode.Ignore;
                outputContainer.pickingMode = PickingMode.Ignore;
            }
            else if (!string.IsNullOrEmpty(typeStyle?.Tag))
            {
                _tag = new Label(HeaderTagText()) { name = "fg-node-tag" };
                _tag.AddToClassList("fg-node-tag");
                _tag.pickingMode = PickingMode.Ignore;
                var buttons = titleButtonContainer;
                if (buttons != null && buttons.parent == header) header.Insert(header.IndexOf(buttons), _tag);
                else header.Add(_tag);
            }

            if (typeStyle != null && typeStyle.Dashed)
            {
                var border = this.Q("node-border") ?? (VisualElement)this;
                _dashOverlay = new VisualElement { name = "fg-node-dash", pickingMode = PickingMode.Ignore };
                _dashOverlay.style.position = Position.Absolute;
                _dashOverlay.style.left = -1f;
                _dashOverlay.style.top = -1f;
                _dashOverlay.style.right = -1f;
                _dashOverlay.style.bottom = -1f;
                _dashOverlay.generateVisualContent += DrawDashedBorder;
                border.Add(_dashOverlay);
            }
        }

        private void DrawDashedBorder(MeshGenerationContext ctx)
        {
            ResolveHeaderColors(out _, out var line);
            var r = _dashOverlay.contentRect;
            var p = ctx.painter2D;
            p.strokeColor = line;
            p.lineWidth = 1.5f;
            const float dash = 6f, gap = 4f;
            void Dashes(Vector2 a, Vector2 b)
            {
                float len = Vector2.Distance(a, b);
                var dir = (b - a) / Mathf.Max(len, 0.001f);
                for (float t = 0f; t < len; t += dash + gap)
                {
                    p.BeginPath();
                    p.MoveTo(a + dir * t);
                    p.LineTo(a + dir * Mathf.Min(t + dash, len));
                    p.Stroke();
                }
            }
            float inset = 0.75f;
            Dashes(new Vector2(r.xMin + 8f, r.yMin + inset), new Vector2(r.xMax - 8f, r.yMin + inset));
            Dashes(new Vector2(r.xMax - inset, r.yMin + 8f), new Vector2(r.xMax - inset, r.yMax - 8f));
            Dashes(new Vector2(r.xMax - 8f, r.yMax - inset), new Vector2(r.xMin + 8f, r.yMax - inset));
            Dashes(new Vector2(r.xMin + inset, r.yMax - 8f), new Vector2(r.xMin + inset, r.yMin + 8f));
        }

        /// <summary>
        /// Paints the identity: header fill (band colour, or neutral in "Line" mode) with its coloured top line, the
        /// icon tint, a pill's fill and border. Re-run after a colour or header-style change and after GraphView's
        /// layout passes (which drop inline styles).
        /// </summary>
        private void ApplyNodeColor()
        {
            ResolveHeaderColors(out var band, out var line);
            bool bandMode = GraphEditorPrefs.NodeHeaderStyle == NodeHeaderStyle.Band;
            var fill = bandMode ? band : NeutralHeader;

            // The body stays neutral (USS); only the header carries the type's colour.
            var body = this.Q("contents");
            if (body != null) body.style.backgroundColor = new StyleColor(StyleKeyword.Null);

            if (_icon != null) _icon.Tint = line;

            var header = titleContainer;
            var border = this.Q("node-border") ?? (VisualElement)this;
            if (_isPill)
            {
                if (header != null)
                {
                    header.style.backgroundColor = new StyleColor(Color.clear);
                    header.style.borderTopWidth = 0f;
                }
                border.style.backgroundColor = fill;
                if (_runStatus == GraphRunNodeStatus.None) ApplyBorder(border, line, 2f);
            }
            else if (header != null)
            {
                header.style.backgroundColor = fill;
                header.style.borderTopWidth = 3f;
                header.style.borderTopColor = line;
            }

            if (_dashOverlay != null)
            {
                if (_runStatus == GraphRunNodeStatus.None) ApplyBorder(border, Color.clear, 1f);
                _dashOverlay.MarkDirtyRepaint();
            }
        }
    }
}
