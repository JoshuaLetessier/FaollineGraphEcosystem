using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphCore.Editor
{
    /// <summary>How a node is drawn: a card (header + body) or a compact pill (header only, ports in it).</summary>
    public enum NodeShape
    {
        Card,
        Pill
    }

    /// <summary>
    /// The visual identity of a node type on the canvas: its accent colour (header line, icon, ports), the darker
    /// header fill used in "band" headers, its icon, the small capitals tag shown in the header, its shape, and
    /// whether its border is dashed (a non-executing reference).
    /// </summary>
    public sealed class NodeTypeStyle
    {
        /// <summary>Bright colour of the type: header line, icon.</summary>
        public Color Accent;

        /// <summary>Header fill in band mode. Null = derived from <see cref="Accent"/>.</summary>
        public Color? Band;

        public GraphIcon Icon = GraphIcon.None;

        /// <summary>Small capitals shown at the right of a card's header (e.g. "STATEMENT"). Empty = none.</summary>
        public string Tag = string.Empty;

        public NodeShape Shape = NodeShape.Card;

        /// <summary>Dashed border (a reference that is never executed, like a GraphLink).</summary>
        public bool Dashed;

        /// <summary>The band fill: <see cref="Band"/>, else the accent darkened.</summary>
        public Color ResolvedBand => Band ?? NodeTypeStyleRegistry.Darken(Accent);
    }

    /// <summary>
    /// Opt-in map from a node type id (<see cref="BaseNodeData.NodeType"/>) to its <see cref="NodeTypeStyle"/>.
    /// graphcore registers its universal types; each lib registers its own (from an <c>[InitializeOnLoad]</c>) —
    /// the same pattern as <see cref="NodeTypeColorRegistry"/>, which still works as a colour-only fallback.
    /// </summary>
    [InitializeOnLoad]
    public static class NodeTypeStyleRegistry
    {
        private static readonly Dictionary<string, NodeTypeStyle> Styles = new Dictionary<string, NodeTypeStyle>();

        static NodeTypeStyleRegistry() => RegisterGraphCoreDefaults();

        /// <summary>Registers the style of <paramref name="nodeType"/>; the last registration wins.</summary>
        public static void Register(string nodeType, NodeTypeStyle style)
        {
            if (string.IsNullOrEmpty(nodeType) || style == null) return;
            Styles[nodeType] = style;
        }

        /// <summary>Removes the style of <paramref name="nodeType"/> (no-op if none).</summary>
        public static void Unregister(string nodeType)
        {
            if (!string.IsNullOrEmpty(nodeType)) Styles.Remove(nodeType);
        }

        public static bool TryGet(string nodeType, out NodeTypeStyle style)
        {
            style = null;
            return !string.IsNullOrEmpty(nodeType) && Styles.TryGetValue(nodeType, out style);
        }

        /// <summary>A header fill from a bright accent: the same hue, about 58 % of its brightness.</summary>
        public static Color Darken(Color c) => new Color(c.r * 0.58f, c.g * 0.58f, c.b * 0.58f, 1f);

        /// <summary>An accent from a (darker) fill chosen by hand: mixed 35 % towards white.</summary>
        public static Color Lighten(Color c) => Color.Lerp(new Color(c.r, c.g, c.b, 1f), Color.white, 0.35f);

        internal static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.gray;

        /// <summary>The ecosystem palette for graphcore's own node types (also re-applied by tests).</summary>
        public static void RegisterGraphCoreDefaults()
        {
            Register(StartNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = Hex("#4caf6e"), Band = Hex("#2f5e3e"), Icon = GraphIcon.Play, Tag = "START", Shape = NodeShape.Pill
            });
            Register(StatementNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = Hex("#8a9bb3"), Band = Hex("#3a4452"), Icon = GraphIcon.Lines, Tag = "STATEMENT"
            });
            Register(ChoiceNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = Hex("#e0a43c"), Band = Hex("#6b4f1f"), Icon = GraphIcon.Branch, Tag = "CHOICE"
            });
            Register(SubGraphNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = Hex("#a070e0"), Band = Hex("#4a3570"), Icon = GraphIcon.Layers, Tag = "SUBGRAPH"
            });
            Register(EndNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = Hex("#e05c5c"), Band = Hex("#6b2e2e"), Icon = GraphIcon.Flag, Tag = "END", Shape = NodeShape.Pill
            });
            Register(GraphLinkNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = Hex("#9aa3ad"), Band = Hex("#3a3f45"), Icon = GraphIcon.Link, Tag = "LINK", Dashed = true
            });
        }
    }

    /// <summary>Node header look: a coloured band, or a grey header with a coloured top line.</summary>
    public enum NodeHeaderStyle
    {
        Band,
        Line
    }

    /// <summary>Graph editor preferences shared by every graph editor (stored in EditorPrefs).</summary>
    public static class GraphEditorPrefs
    {
        private const string HeaderStyleKey = "Faolline.GraphCore.Editor.NodeHeaderStyle";

        /// <summary>Raised after <see cref="NodeHeaderStyle"/> changes; open canvases repaint their nodes.</summary>
        public static event Action NodeHeaderStyleChanged;

        private const string MiniMapKey = "Faolline.GraphCore.Editor.ShowMiniMap";

        /// <summary>Raised after <see cref="ShowMiniMap"/> changes; open canvases show or hide their minimap.</summary>
        public static event Action ShowMiniMapChanged;

        /// <summary>Minimap in the canvas corner. Off by default.</summary>
        public static bool ShowMiniMap
        {
            get => EditorPrefs.GetBool(MiniMapKey, false);
            set
            {
                if (value == ShowMiniMap) return;
                EditorPrefs.SetBool(MiniMapKey, value);
                ShowMiniMapChanged?.Invoke();
            }
        }

        /// <summary>Band (default) or Line headers.</summary>
        public static NodeHeaderStyle NodeHeaderStyle
        {
            get => (NodeHeaderStyle)EditorPrefs.GetInt(HeaderStyleKey, (int)NodeHeaderStyle.Band);
            set
            {
                if (value == NodeHeaderStyle) return;
                EditorPrefs.SetInt(HeaderStyleKey, (int)value);
                NodeHeaderStyleChanged?.Invoke();
            }
        }
    }
}
