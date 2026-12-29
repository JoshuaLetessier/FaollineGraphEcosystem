using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Faolline.GraphLocalization.Editor;
using Faolline.GraphLogging.Editor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>The script of one character: a document to read and print as it is.</summary>
    internal static class VoiceScriptHtml
    {
        // Rich text tags only: "a < b" and "<3" are words of the line.
        private static readonly Regex Tags = new Regex(@"</?[a-zA-Z#][^<>]*>");
        private static readonly Regex Variable = new Regex(@"(?<!\{)\{[^{}]+\}(?!\})");
        private static readonly Regex Breaks = new Regex(@"<br\s*/?>", RegexOptions.IgnoreCase);

        private const string Style =
            "body{font-family:Georgia,serif;max-width:46em;margin:2em auto;padding:0 1em;line-height:1.45;color:#111}" +
            "h2{border-bottom:1px solid #999;margin-top:2em}" +
            "article{margin:1.5em 0;break-inside:avoid}" +
            ".before,.info{color:#555;font-size:.85em;margin:.15em 0}" +
            ".line{font-size:1.2em;margin:.3em 0;white-space:pre-wrap}" +
            ".note{font-style:italic;margin:.15em 0;white-space:pre-wrap}";

        public static string Write(string character, string locale, IReadOnlyList<VoiceScriptLine> lines,
            Func<string, string> nameOf)
        {
            var html = new StringBuilder();
            var title = Escape($"{character} ({locale})");
            html.Append("<!DOCTYPE html>\n<html lang=\"").Append(Escape(locale)).Append("\">\n<head>\n<meta charset=\"utf-8\">\n")
                .Append("<title>").Append(title).Append("</title>\n<style>").Append(Style).Append("</style>\n</head>\n<body>\n")
                .Append("<h1>").Append(title).Append("</h1>\n");

            // Punctuation standing alone, as French writes it, is not a word.
            int words = lines.Sum(l => Plain(l.Text).Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                .Count(w => w.Any(char.IsLetterOrDigit)));
            Paragraph("info", (lines.Count == 1 ? Tr.T("1 line") : Tr.F("{0} lines", lines.Count)) + ", "
                              + (words == 1 ? Tr.T("1 word") : Tr.F("{0} words", words)));

            foreach (var dialogue in lines.GroupBy(l => l.Dialogue))
            {
                html.Append("<h2>").Append(Escape(dialogue.Key)).Append("</h2>\n");
                foreach (var line in dialogue)
                {
                    html.Append("<article>\n");
                    foreach (var before in line.LeadIns) Paragraph("before", Describe(before, nameOf));
                    var text = Plain(line.Text);
                    Paragraph("line", text.Length > 0 ? text : Tr.F("(no text in this language; source: {0})", Plain(line.SourceText)));
                    if (line.Note.Length > 0) Paragraph("note", Tr.F("Note: {0}", line.Note));
                    if (line.RecordedText.Length > 0) Paragraph("info", Tr.F("Recorded from: “{0}”", Plain(line.RecordedText)));
                    if (line.Take == GraphLocalization.VoiceTakeState.ToRedo) Paragraph("info", Tr.T("To redo"));
                    if (HasVariable(line)) Paragraph("info", Tr.T("Contains a variable: ask for its value."));
                    Paragraph("info", Tr.F("File name: {0}", line.FileName));
                    html.Append("</article>\n");
                }
            }
            return html.Append("</body>\n</html>\n").ToString();

            void Paragraph(string kind, string content)
                => html.Append("<p class=\"").Append(kind).Append("\">").Append(Escape(content)).Append("</p>\n");
        }

        private static string Describe(VoiceLeadIn before, Func<string, string> nameOf) => before.Kind switch
        {
            VoiceLeadInKind.Line => $"{nameOf(before.SpeakerId)}: {Plain(before.Text)}",
            VoiceLeadInKind.Choice => Tr.F("Player chooses: {0}", Plain(before.Text)),
            VoiceLeadInKind.SubDialogue => Tr.F("After the dialogue {0}", before.Text),
            _ => Tr.T("Start of the dialogue")
        };

        private static string Plain(string text) => Tags.Replace(Breaks.Replace(text ?? string.Empty, "\n"), string.Empty);

        /// <summary>Whether the line holds a <c>{name}</c> the actor cannot guess.</summary>
        internal static bool HasVariable(VoiceScriptLine line)
            => Variable.IsMatch(line.Text.Length > 0 ? line.Text : line.SourceText);

        private static string Escape(string text) => WebUtility.HtmlEncode(text);
    }
}
