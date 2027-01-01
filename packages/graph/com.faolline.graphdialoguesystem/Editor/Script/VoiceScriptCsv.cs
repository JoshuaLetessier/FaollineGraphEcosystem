using Faolline.Graph.Localization.Editor;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using Faolline.EditorTools;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>The lines as a spreadsheet file.</summary>
    internal static class VoiceScriptCsv
    {
        /// <param name="withSource">Whether the source text is shown beside the translated one.</param>
        /// <param name="nameOf">The name shown for a speaker id.</param>
        public static string Write(IEnumerable<VoiceScriptLine> lines, bool withSource, System.Func<string, string> nameOf,
            string separator = null)
        {
            separator ??= CultureInfo.CurrentCulture.TextInfo.ListSeparator;
            var csv = new StringBuilder();
            Row(new[]
            {
                Tr.T("Dialogue"), Tr.T("Speaker"), Tr.T("Text"), withSource ? Tr.T("Source text") : null, Tr.T("Voiced"),
                Tr.T("State"), Tr.T("Take"), Tr.T("Note"), Tr.T("Recorded from"), Tr.T("Variable"), Tr.T("File name")
            });
            foreach (var line in lines)
                Row(new[]
                {
                    line.Dialogue, nameOf(line.SpeakerId), line.Text, withSource ? line.SourceText : null,
                    line.Voiced ? Tr.T("yes") : Tr.T("no"), State(line.Status), Take(line.Take),
                    line.Note, line.RecordedText,
                    VoiceScriptHtml.HasVariable(line) ? Tr.T("yes") : string.Empty, line.FileName
                });
            return csv.ToString();

            // A null cell is a column left out.
            void Row(string[] cells) => csv.Append(string.Join(separator, cells.Where(c => c != null).Select(Cell))).Append("\r\n");
        }

        private static string State(LocalizedLineStatus status) => status switch
        {
            LocalizedLineStatus.MissingText => Tr.T("no text yet"),
            LocalizedLineStatus.MissingVoice => Tr.T("no voice yet"),
            LocalizedLineStatus.VoiceToRedo => Tr.T("voice to redo"),
            _ => Tr.T("complete")
        };

        private static string Take(VoiceTakeState take) => take switch
        {
            VoiceTakeState.Provisional => Tr.T("Provisional"),
            VoiceTakeState.Final => Tr.T("Final"),
            VoiceTakeState.ToRedo => Tr.T("To redo"),
            _ => string.Empty
        };

        /// <summary>A cell, quoted. A text a spreadsheet would read as a formula is preceded by a tab.</summary>
        public static string Cell(string text)
        {
            text ??= string.Empty;
            if (text.Length > 0 && "=+-@".IndexOf(text[0]) >= 0) text = "\t" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}
