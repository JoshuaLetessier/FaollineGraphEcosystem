using System.Collections.Generic;
using Faolline.EditorTools;

namespace Faolline.Graph.Localization.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphInspectorLocalizationFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Apply to all nodes"] = "Appliquer à tous",
            ["Localization (Graph)"] = "Localisation (graphe)",
            ["Localized Assets"] = "Assets localisés",
            ["Font"] = "Police",
            ["Video"] = "Vidéo",
            ["Texture"] = "Texture",
            ["Sprite"] = "Sprite",
            ["Audio"] = "Audio",
            ["Text"] = "Texte",
        };
    }
}
