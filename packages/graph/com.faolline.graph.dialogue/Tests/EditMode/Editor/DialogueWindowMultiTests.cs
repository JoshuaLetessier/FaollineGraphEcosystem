using NUnit.Framework;
using UnityEngine;
using Faolline.Graph.Dialogue.Editor;

namespace Faolline.Graph.Dialogue.Tests
{
    /// <summary>
    /// EditMode test: two windows on two different dialogue graphs coexist, and loading the second
    /// does not change what the first has loaded (FR-009 — opening a second asset must not disturb the
    /// first). The full focus-or-create asset-double-click path (OnOpenAsset) needs real on-disk assets
    /// and is exercised manually per quickstart; this verifies the underlying per-window isolation.
    /// </summary>
    public class DialogueWindowMultiTests
    {
        [Test]
        public void TwoWindows_HoldIndependentGraphs()
        {
            var w1 = new DialogueGraphEditorPanel();
            var w2 = new DialogueGraphEditorPanel();
            var g1 = ScriptableObject.CreateInstance<DialogueGraph>();
            var g2 = ScriptableObject.CreateInstance<DialogueGraph>();
            try
            {
                w1.LoadGraph(g1);
                w2.LoadGraph(g2);

                Assert.AreSame(g1, w1.LoadedGraph, "Window 1 keeps its own graph.");
                Assert.AreSame(g2, w2.LoadedGraph, "Window 2 loads a different graph...");
                Assert.AreNotSame(w1.LoadedGraph, w2.LoadedGraph,
                    "...without disturbing window 1.");
            }
            finally
            {
                w1?.Teardown();
                w2?.Teardown();
                Object.DestroyImmediate(g1);
                Object.DestroyImmediate(g2);
            }
        }
    }
}
