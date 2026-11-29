using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The canvas view of a <see cref="GraphNoteData"/>: GraphView's sticky note (editable title and text,
    /// resizable) in its dark theme, kept in sync with the data. Purely an authoring aid.
    /// </summary>
    public sealed class BaseNoteView : StickyNote
    {
        /// <summary>The note this view shows and edits.</summary>
        public GraphNoteData NoteData { get; }

        /// <summary>Raised after the title, text, position or size changed in the data.</summary>
        public System.Action DataChanged;

        public BaseNoteView(GraphNoteData data)
        {
            NoteData = data;
            AddToClassList("fg-note");
            theme = StickyNoteTheme.Black;
            fontSize = StickyNoteFontSize.Small;
            title = data.Title;
            contents = data.Text;
            SetPosition(new Rect(data.Position, data.Size));
            RegisterCallback<StickyNoteChangeEvent>(_ => SyncToData());
        }

        /// <summary>
        /// Copies the view's title, text, position and size into the data; raises <see cref="DataChanged"/> when
        /// something changed. Runs on every sticky-note edit and when the canvas is saved.
        /// </summary>
        public void SyncToData()
        {
            var rect = CurrentRect();
            bool changed = NoteData.Title != (title ?? string.Empty) || NoteData.Text != (contents ?? string.Empty);
            NoteData.Title = title;
            NoteData.Text = contents;
            if (!float.IsNaN(rect.x) && !float.IsNaN(rect.y))
            {
                if (NoteData.Position != rect.position) { NoteData.Position = rect.position; changed = true; }
                if (rect.width > 1f && rect.height > 1f && NoteData.Size != rect.size) { NoteData.Size = rect.size; changed = true; }
            }
            if (changed) DataChanged?.Invoke();
        }

        // GetPosition reads the layout, which is empty until the canvas is drawn: saving a canvas that was never
        // shown would move every note to (0,0). SetPosition, dragging and resizing all write the inline style:
        // read that, falling back to the layout for a value the style does not hold.
        private Rect CurrentRect()
        {
            var laid = layout;
            float Pick(StyleLength s, float fallback) => s.keyword == StyleKeyword.Undefined ? s.value.value : fallback;
            return new Rect(Pick(style.left, laid.x), Pick(style.top, laid.y), Pick(style.width, laid.width), Pick(style.height, laid.height));
        }
    }
}
