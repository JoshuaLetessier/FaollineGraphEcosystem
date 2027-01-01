using Faolline.GraphLogging.Editor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>
    /// Canvas view for <see cref="DialogueLineNodeData"/>. One input "in" and one output "out". The body shows
    /// who speaks (a coloured initial + the speaker key), the expression when it is not neutral, the line text
    /// when it is too long for the header, then graphcore's rows (await, actions…).
    /// </summary>
    public class DialogueLineNodeView : BaseNodeView
    {
        /// <summary>Header titles longer than this are cut; the full line then shows in the body.</summary>
        public const int HeaderTextLength = 28;

        private readonly DialogueLineNodeData _data;

        public DialogueLineNodeView(DialogueLineNodeData data)
        {
            _data = data;
            title = Tr.T("Line");
            AddToClassList("gd-node-line");
            Initialize(data);
        }

        protected override void OnBuildView()
        {
            var input = Port.Create<DialogueEdgeView>(
                Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            input.portName = "in";
            inputContainer.Add(input);

            var output = Port.Create<DialogueEdgeView>(
                Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            output.portName = "out";
            outputContainer.Add(output);
        }

        protected override void OnBuildContent()
        {
            var speakerKey = _data?.SpeakerKey;
            var row = new VisualElement { name = "gd-speaker-row", pickingMode = PickingMode.Ignore };
            row.AddToClassList("fg-row");
            row.style.alignItems = Align.Center;
            var badge = new Label(Initial(speakerKey)) { name = "gd-speaker-badge", pickingMode = PickingMode.Ignore };
            badge.AddToClassList("fg-speaker-badge");
            badge.style.backgroundColor = SpeakerColor(speakerKey);
            row.Add(badge);
            var speakerLabel = new Label(string.IsNullOrEmpty(speakerKey) ? Tr.T("(no speaker)") : speakerKey) { pickingMode = PickingMode.Ignore };
            speakerLabel.AddToClassList("fg-row-value");
            speakerLabel.AddToClassList("gd-node-speaker");
            row.Add(speakerLabel);
            AddToBody(row);

            var text = _data?.Title;
            if (!string.IsNullOrEmpty(text) && text.Length > HeaderTextLength) AddPreview(text);

            var expression = _data?.ExpressionKey;
            if (!string.IsNullOrEmpty(expression) && expression != "neutral")
                AddChip(expression, ChipGrey, Tr.T("Expression"));

            AddDefaultContent();
        }

        /// <summary>The badge letter: the speaker key's first letter or digit, "?" when unset.</summary>
        public static string Initial(string speakerKey)
        {
            if (!string.IsNullOrEmpty(speakerKey))
                foreach (var c in speakerKey)
                    if (char.IsLetterOrDigit(c)) return char.ToUpperInvariant(c).ToString();
            return "?";
        }

        /// <summary>A stable colour per speaker key (same key, same colour, in every graph); grey when unset.</summary>
        public static Color SpeakerColor(string speakerKey)
        {
            if (string.IsNullOrEmpty(speakerKey)) return new Color(0.35f, 0.35f, 0.35f);
            unchecked
            {
                uint h = 2166136261;
                foreach (var c in speakerKey) h = (h ^ c) * 16777619;
                return Color.HSVToRGB((h % 360) / 360f, 0.5f, 0.72f);
            }
        }
    }
}
