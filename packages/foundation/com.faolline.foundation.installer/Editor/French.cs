using System.Collections.Generic;

namespace Faolline.Installer
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class InstallerFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["(no ref)"] = "(aucune réf)",
            ["Applied."] = "Appliqué.",
            ["Apply"] = "Appliquer",
            ["Apply failed: "] = "Échec : ",
            ["Applying  (+{0} / -{1})…"] = "Application (+{0} / -{1})…",
            ["Checking installed packages…"] = "Vérification des paquets installés…",
            ["Failed to list packages: "] = "Impossible de lister les paquets : ",
            ["Faolline Tools"] = "Outils Faolline",
            ["Faolline Tools — Modules"] = "Outils Faolline — Modules",
            ["FaollineModules.json not found."] = "FaollineModules.json introuvable.",
            ["Force Update All"] = "Tout forcer",
            ["Force-updating {0} package(s)…"] = "Mise à jour forcée de {0} paquet(s)…",
            ["Loading…"] = "Chargement…",
            ["New/updated packages will be pinned to '{0}' — matching the installed Graph Core."] = "Les paquets nouveaux ou mis à jour seront épinglés sur « {0} », comme le Graph Core installé.",
            ["New/updated packages will be pulled from '{0}' (this repo's configured default)."] = "Les paquets nouveaux ou mis à jour seront tirés de « {0} » (valeur par défaut de ce dépôt).",
            ["Nothing to change."] = "Rien à changer.",
            ["Nothing to update."] = "Rien à mettre à jour.",
            ["Ready — all packages up to date."] = "Prêt — tous les paquets sont à jour.",
            ["Ready — {0} update(s) available."] = "Prêt — {0} mise(s) à jour disponible(s).",
            ["Tick the packages to install. Dependencies are added automatically. Only the packages listed here are offered — samples and verification packages are never pulled in."] = "Cochez les paquets à installer. Les dépendances sont ajoutées automatiquement. Seuls les paquets listés ici sont proposés : les paquets d’exemples et de vérification ne sont jamais tirés.",
            ["Update All ({0})"] = "Tout MàJ ({0})",
            ["Updating {0} package(s)…"] = "Mise à jour de {0} paquet(s)…",
            ["required"] = "requis",
            ["installed"] = "installé",
            ["Common"] = "Commun",
            ["Graph"] = "Graphe",
            ["Localization"] = "Localisation",
            ["Accessibility"] = "Accessibilité",
            ["Save"] = "Sauvegarde",
        };
    }
}
