using System.Collections.Generic;
using Faolline.Accessibility.Editor;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphDialogueAuditFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Write its text in that language."] = "Écrivez son texte dans cette langue.",
            ["The line '{0}' of '{1}' has a voice but no text in '{2}'."] = "La réplique « {0} » de « {1} » a une voix mais pas de texte en « {2} ».",
            ["players who are deaf or hard of hearing"] = "les joueurs sourds ou malentendants",
            ["Xbox Accessibility Guideline 104 (subtitles for all speech)"] = "Xbox Accessibility Guideline 104 (sous-titres pour toute parole)",
            ["Voiced lines without text"] = "Répliques avec voix sans texte",
        };
    }
}
