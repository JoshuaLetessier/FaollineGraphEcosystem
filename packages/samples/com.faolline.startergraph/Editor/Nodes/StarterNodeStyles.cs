using UnityEditor;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;

namespace Faolline.StarterGraph.Editor
{
    /// <summary>
    /// Registers the canvas identity of this lib's own node type in graphcore's <see cref="NodeTypeStyleRegistry"/>
    /// — the place to give a new node type its colour, icon and tag. The starter statement reuses the look of
    /// graphcore's statement node.
    /// </summary>
    [InitializeOnLoad]
    public static class StarterNodeStyles
    {
        static StarterNodeStyles() => Register();

        /// <summary>Registers the starter node styles (also re-applied by tests).</summary>
        public static void Register()
        {
            if (NodeTypeStyleRegistry.TryGet(StatementNodeData.NodeTypeId, out var statement))
            {
                NodeTypeStyleRegistry.Register(StarterStatementNodeData.NodeTypeId, new NodeTypeStyle
                {
                    Accent = statement.Accent,
                    Band = statement.Band,
                    Icon = statement.Icon,
                    Tag = statement.Tag
                });
            }
        }
    }
}
