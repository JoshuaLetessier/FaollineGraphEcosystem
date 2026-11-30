using UnityEditor;
using UnityEngine;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// How-to notes for the sample graphs the libs generate: the instructions live in the graph, as a sticky note
    /// above its nodes, instead of a console line read once and lost.
    /// </summary>
    public static class SampleNotes
    {
        /// <summary>
        /// Adds a sticky note with <paramref name="text"/> above the top-left node of <paramref name="graph"/> and
        /// saves the asset. Returns the note.
        /// </summary>
        public static GraphNoteData Add(BaseGraph graph, string text, string title = "How to use this sample")
        {
            if (graph == null) return null;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            foreach (var node in graph.Nodes)
                if (node != null) min = Vector2.Min(min, node.Position);
            if (min.x == float.MaxValue) min = Vector2.zero;

            var note = new GraphNoteData
            {
                Id = System.Guid.NewGuid().ToString("D"),
                Title = title,
                Text = text,
                Size = new Vector2(360, 150),
                Position = min + new Vector2(0, -190),
            };
            graph.AddNote(note);
            EditorUtility.SetDirty(graph);
            AssetDatabase.SaveAssets();
            return note;
        }
    }
}
