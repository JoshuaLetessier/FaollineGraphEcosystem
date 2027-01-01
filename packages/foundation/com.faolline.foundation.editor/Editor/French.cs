using System.Collections.Generic;

namespace Faolline.EditorTools
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class EditorToolsFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Language of the windows"] = "Langue des fenêtres",
            ["Windows already open change when reopened."] = "Les fenêtres déjà ouvertes changent à leur réouverture.",
        };
    }
}
