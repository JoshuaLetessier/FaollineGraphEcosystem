using System.Collections.Generic;
using Faolline.GraphLogging.Editor;

namespace Faolline.GraphImport.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphImportFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Commit"] = "Appliquer",
            ["⚠ conflict — will be skipped"] = "⚠ conflit : sera ignoré",
            ["{0} asset(s) proposed, {1} conflict(s)"] = "{0} asset(s) proposé(s), {1} conflit(s)",
            ["Build dialogue plan"] = "Préparer le plan",
            ["SpeakerKey,Table mapping: created speakers take their mapped localization group, and existing speakers referenced by the dialogues are realigned with it on Commit."] = "Correspondance SpeakerKey,Table : les personnages créés prennent leur groupe de localisation, et ceux que les dialogues utilisent déjà sont réalignés au Commit.",
            ["Speaker tables CSV (optional)"] = "CSV des personnages (option)",
            ["Speaker folder"] = "Dossier des personnages",
            ["Path template"] = "Modèle de chemin",
            ["Interchange JSON"] = "JSON d’échange",
            ["Dialogues"] = "Dialogues",
            ["Graph Import"] = "Import de graphes",
        };
    }
}
