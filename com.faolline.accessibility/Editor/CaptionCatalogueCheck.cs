using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Sounds listed twice and captions too long for two lines.</summary>
    public sealed class CaptionCatalogueCheck : IAccessibilityCheck
    {
        public string Title => "Caption catalogues";
        public string Guideline => "Xbox Accessibility Guideline 104 (two lines, 40 characters)";
        public string Hinders => "players who read the captions";

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(CaptionCatalogue)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var catalogue = AssetDatabase.LoadAssetAtPath<CaptionCatalogue>(path);
                if (catalogue == null) continue;
                var seen = new HashSet<AudioClip>();
                for (int i = 0; i < catalogue.entries.Count; i++)
                {
                    var entry = catalogue.entries[i];
                    if (entry == null) continue;
                    foreach (var sound in entry.sounds)
                        if (sound != null && !seen.Add(sound))
                            findings.Add(new AuditFinding(path, $"'{sound.name}' is in two entries of '{catalogue.name}'.",
                                "Keep it in one: only the first is used.", $"entry {i} {sound.name}"));
                    if (Captions.LineCount(entry.text) > 2)
                        findings.Add(new AuditFinding(path, $"\"{entry.text}\" needs more than two lines.",
                            "Shorten it to 80 characters or so.", $"entry {i} text"));
                }
            }
        }
    }
}
