using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>
    /// The file name expected for a line's recording: dialogue, speaker and the line's id. It depends on nothing that
    /// changes when lines are added, moved or reworded.
    /// </summary>
    internal static class VoiceFileNames
    {
        private const string NoSpeaker = "nospeaker";

        public static string Name(string dialogue, string speakerId, string lineId, bool wholeId = false)
        {
            string id;
            if (Guid.TryParse(lineId, out var guid)) id = wholeId ? guid.ToString("N") : guid.ToString("N").Substring(0, 8);
            else
            {
                // An id written by hand keeps its underscores: it is the last part. When other characters have to go,
                // a mark of the id as written keeps "a.b" apart from "a-b", whatever the other lines are.
                id = Clean(lineId, keep: '_');
                if (id != lineId) id += "-" + Mark(lineId);
            }
            var speaker = string.IsNullOrEmpty(speakerId) ? NoSpeaker : speakerId;
            return $"{Part(dialogue)}_{Part(speaker)}_{id}";
        }

        /// <summary>Names every line, each differently. Returns how many needed more than the short name.</summary>
        public static int Assign(IReadOnlyList<VoiceScriptLine> lines)
        {
            foreach (var line in lines) line.FileName = Name(line.Dialogue, line.SpeakerId, line.LineId);

            var twins = Shared(lines);
            foreach (var line in twins) line.FileName = Name(line.Dialogue, line.SpeakerId, line.LineId, wholeId: true);

            // Ids written by hand that differ only by characters a file name does not keep.
            var taken = new HashSet<string>(lines.Select(l => l.FileName), StringComparer.OrdinalIgnoreCase);
            foreach (var group in Shared(lines).GroupBy(l => l.FileName, StringComparer.OrdinalIgnoreCase))
            {
                int number = 1;
                foreach (var line in group.OrderBy(l => l.LineId, StringComparer.Ordinal).Skip(1))
                {
                    string name;
                    do name = group.Key + "-" + (++number).ToString(CultureInfo.InvariantCulture);
                    while (!taken.Add(name));
                    line.FileName = name;
                }
            }
            return twins.Count;
        }

        private static List<VoiceScriptLine> Shared(IReadOnlyList<VoiceScriptLine> lines)
            => lines.GroupBy(l => l.FileName, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).SelectMany(g => g).ToList();

        /// <summary>A text as part of a file name: no accent, and only letters, digits and dashes.</summary>
        internal static string Part(string text) => Clean(text, keep: '-');

        private static string Clean(string text, char keep)
        {
            var name = new StringBuilder();
            foreach (var c in (text ?? string.Empty).Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                name.Append(char.IsLetterOrDigit(c) || c == keep ? c : '-');
            }
            // A leading dash reads as a formula in a spreadsheet and as an option on a command line.
            return name.ToString().Trim('-').Normalize(NormalizationForm.FormC);
        }

        // FNV-1a: the same for an id on every machine and every version.
        private static string Mark(string text)
        {
            uint hash = 2166136261;
            unchecked
            {
                foreach (var c in text) hash = (hash ^ c) * 16777619;
            }
            return (hash & 0xFFFF).ToString("x4", CultureInfo.InvariantCulture);
        }
    }
}
