using UnityEditor;
using UnityEngine;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphQuest.Editor
{
    /// <summary>
    /// Registers the canvas identity of the quest objective node (blue header, target icon, "OBJECTIVE" tag) in
    /// graphcore's <see cref="NodeTypeStyleRegistry"/>.
    /// </summary>
    [InitializeOnLoad]
    public static class QuestNodeStyles
    {
        static QuestNodeStyles() => Register();

        /// <summary>Registers the quest node styles (also re-applied by tests).</summary>
        public static void Register()
        {
            NodeTypeStyleRegistry.Register(ObjectiveNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = new Color32(0x4a, 0xa3, 0xe8, 0xff),
                Band = new Color32(0x23, 0x50, 0x6f, 0xff),
                Icon = GraphIcon.Target,
                Tag = "OBJECTIVE"
            });
        }
    }
}
