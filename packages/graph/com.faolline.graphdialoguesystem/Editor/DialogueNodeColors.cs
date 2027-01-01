using UnityEditor;
using UnityEngine;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>
    /// Registers the canvas identity of the dialogue line node (teal header, speech-bubble icon, "LINE" tag) in
    /// graphcore's <see cref="NodeTypeStyleRegistry"/>. Start, Choice, SubGraph and End are graphcore types and
    /// keep the ecosystem palette registered by graphcore.
    /// </summary>
    [InitializeOnLoad]
    public static class DialogueNodeColors
    {
        static DialogueNodeColors() => Register();

        /// <summary>Registers the dialogue node styles (also re-applied by tests).</summary>
        public static void Register()
        {
            NodeTypeStyleRegistry.Register(DialogueLineNodeData.NodeTypeId, new NodeTypeStyle
            {
                Accent = new Color32(0x36, 0xb8, 0xa8, 0xff),
                Band = new Color32(0x1f, 0x5a, 0x53, 0xff),
                Icon = GraphIcon.Message,
                Tag = "LINE"
            });
        }
    }
}
