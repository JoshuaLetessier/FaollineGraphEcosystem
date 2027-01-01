using System.Collections.Generic;

namespace Faolline.GraphLogging.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphLoggingFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Change Log Category Override"] = "Changer une catégorie de logs",
            ["Change Log Group Default"] = "Changer un groupe de logs",
            ["No category has logged yet."] = "Aucune catégorie n’a encore écrit.",
            ["Info/Warning are enabled per GROUP (the prefix before the first '.' in a category, e.g. \"GraphCore\" for \"GraphCore.Context\") — flip a whole lib on/off in one place, and any category discovered later under it inherits that default automatically. A category row only needs its own toggle when it diverges from its group, and clears itself once it matches again. A group appears here the first time one of its categories logs. Errors are never gated — always visible."] = "Info et Warning s’activent par GROUPE (le préfixe avant le premier « . » d’une catégorie, par exemple « GraphCore » pour « GraphCore.Context ») : on coupe ou rallume une lib entière d’un geste, et toute catégorie découverte ensuite en hérite. Une catégorie n’a son propre réglage que lorsqu’elle s’écarte de son groupe, et le perd dès qu’elle le rejoint. Un groupe apparaît ici la première fois qu’une de ses catégories écrit. Les erreurs ne sont jamais filtrées.",
            ["Language of the windows"] = "Langue des fenêtres",
            ["Windows already open change when reopened."] = "Les fenêtres déjà ouvertes changent à leur réouverture.",
        };
    }
}
