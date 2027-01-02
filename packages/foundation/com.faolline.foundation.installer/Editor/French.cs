using System.Collections.Generic;

namespace Faolline.Installer
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class InstallerFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Applied."] = "Appliqué.",
            ["Apply"] = "Appliquer",
            ["Apply failed: "] = "Échec : ",
            ["Applying  (+{0} / -{1})…"] = "Application (+{0} / -{1})…",
            ["Checking installed packages…"] = "Vérification des paquets installés…",
            ["Failed to list packages: "] = "Impossible de lister les paquets : ",
            ["Faolline Tools"] = "Outils Faolline",
            ["Faolline Tools — Modules"] = "Outils Faolline — Modules",
            ["FaollineModules.json not found."] = "FaollineModules.json introuvable.",
            ["Align All"] = "Tout aligner",
            ["Aligning {0} package(s)…"] = "Alignement de {0} paquet(s)…",
            ["Installed at '{0}', the installer is at '{1}'."] = "Installé sur « {0} », l’installateur est sur « {1} ».",
            ["Loading…"] = "Chargement…",
            ["Nothing to change."] = "Rien à changer.",
            ["Nothing to update."] = "Rien à mettre à jour.",
            ["Packages are added from '{0}', like this installer."] = "Les paquets sont ajoutés depuis « {0} », comme cet installateur.",
            ["This installer was not added by git URL: it cannot add or update packages here."] = "Cet installateur n’a pas été ajouté par URL git : il ne peut ni ajouter ni mettre à jour de paquets ici.",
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
