using System.Collections.Generic;
using Faolline.Accessibility.Editor;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphLocalizationAuditFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["See 'Voices and memory' in graphlocalization."] = "Voir « Voices and memory » dans graphlocalization.",
            ["players on devices with little memory"] = "les joueurs sur un appareil avec peu de mémoire",
            ["Not an accessibility recommendation: memory, on the devices players have"] = "Pas une recommandation d’accessibilité : la mémoire des appareils des joueurs",
            ["Voices loaded at launch"] = "Voix chargées au lancement",
        };
    }
}
