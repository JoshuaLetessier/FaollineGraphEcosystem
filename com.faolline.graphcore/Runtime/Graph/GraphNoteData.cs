using System;
using UnityEngine;

namespace Faolline.GraphCore
{
    /// <summary>
    /// A sticky note on the canvas: a title and free text at a position, for explaining a graph to whoever reads
    /// it next. Purely an authoring aid, like groups: no runtime effect.
    /// </summary>
    [Serializable]
    public class GraphNoteData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _title = "Note";
        [SerializeField, TextArea] private string _text = string.Empty;
        [SerializeField] private Vector2 _position;
        [SerializeField] private Vector2 _size = new Vector2(220, 140);

        /// <summary>Stable GUID for this note.</summary>
        public string Id { get => _id; set => _id = value; }

        /// <summary>The note's title line.</summary>
        public string Title { get => _title; set => _title = value ?? string.Empty; }

        /// <summary>The note's text.</summary>
        public string Text { get => _text; set => _text = value ?? string.Empty; }

        /// <summary>Canvas position (top-left).</summary>
        public Vector2 Position { get => _position; set => _position = value; }

        /// <summary>Canvas size.</summary>
        public Vector2 Size { get => _size; set => _size = value; }
    }
}
