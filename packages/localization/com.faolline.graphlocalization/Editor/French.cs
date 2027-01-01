using System.Collections.Generic;
using Faolline.GraphLogging.Editor;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphLocalizationFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Cancel"] = "Annuler",
            ["Update"] = "Mettre à jour",
            ["{0} graph text(s) differ from their localization table. Replace each with the table text (the table is the reference)? This can be undone."] = "{0} texte(s) de graphe diffèrent de leur table de localisation. Remplacer chacun par le texte de la table (la table fait référence) ? Annulable.",
            ["Update Graph Texts From Tables"] = "Actualiser les textes des graphes",
            ["{0}  —  {1} keys"] = "{0}  —  {1} clé(s)",
            ["Global keys  ({0})"] = "Clés globales  ({0})",
            ["Graphs"] = "Graphes",
            ["No graphs indexed."] = "Aucun graphe indexé.",
            ["Last build"] = "Dernière construction",
            ["{0}  —  {1} graphs  •  {2} keys"] = "{0}  —  {1} graphe(s)  •  {2} clé(s)",
            ["Create Settings"] = "Créer réglages",
            ["No settings asset"] = "Sans réglages",
            ["Settings"] = "Réglages",
            ["Mode: {0}{1}  |  Validation: {2}"] = "Mode : {0}{1}  |  Validation : {2}",
            ["Refresh"] = "Rafraîchir",
            ["Build All Tables"] = "Construire les tables",
            ["No adapters registered. Make sure your graph lib assemblies are loaded."] = "Aucun adaptateur enregistré. Vérifiez que les assemblies de vos libs de graphes sont chargées.",
            ["Never built"] = "Jamais construit",
            ["Localization Dashboard"] = "Tableau de localisation",
            ["Apply to all nodes"] = "Appliquer à tous",
            ["Localization (Graph)"] = "Localisation (graphe)",
            ["Localized Assets"] = "Assets localisés",
            ["Font"] = "Police",
            ["Video"] = "Vidéo",
            ["Texture"] = "Texture",
            ["Sprite"] = "Sprite",
            ["Audio"] = "Audio",
            ["Text"] = "Texte",
            ["Player Strict Mode"] = "Mode strict du joueur",
            ["Runtime Playback"] = "Lecture en jeu",
            ["Locale Validation"] = "Validation des locales",
            ["Build-time Validation"] = "Validation à la construction",
            ["Auto Build On Save"] = "Construire à l’enregistrement",
            ["Editor"] = "Éditeur",
            ["Build All Tables writes one CSV per lib here. The first locale is the source column (pre-filled from node/choice/speaker text)."] = "Build All Tables écrit ici un CSV par lib. La première locale est la colonne source (préremplie avec les textes des nœuds, choix et personnages).",
            ["CSV Output Folder"] = "Dossier de sortie CSV",
            ["CSV Locales"] = "Locales CSV",
            ["Tables: {0}.\nBuild All Tables generates:\n• Text — text tables only.\n• Asset — asset tables per type (Audio, Sprite…), only for flagged nodes.\n• Both — text tables + per-type asset tables.\nSource Locale = the language the authored text is written in (its column is pre-filled). Empty: Project Locale, else first configured locale (with a build warning)."] = "Tables : {0}.\nBuild All Tables génère :\n• Text : les tables de textes seules.\n• Asset : des tables d’assets par type (Audio, Sprite…), pour les nœuds marqués seulement.\n• Both : les tables de textes et celles d’assets.\nSource Locale = la langue dans laquelle les textes sont écrits (sa colonne est préremplie). Vide : la Project Locale, sinon la première locale configurée (avec un avertissement).",
            ["Source Locale"] = "Locale source",
            ["Tables To Generate"] = "Tables à générer",
            ["Provider"] = "Fournisseur",
            ["Strict — Throw LocalizationException on the first missing key. Use in automated QA or CI test runs."] = "Strict : lève LocalizationException à la première clé manquante. Pour les tests automatisés.",
            ["Audit — Fall back to #key, log a warning, and record missing keys in MissingKeys. Default."] = "Audit : affiche #clé, avertit et note la clé dans MissingKeys. Par défaut.",
            ["Permissive — Missing keys fall back to #key silently. Safe for production builds."] = "Permissive : une clé manquante s’affiche #clé, sans rien dire. Sûr pour les builds de production.",
            ["Strict — Log gaps as errors. Use as a pre-release QA gate to enforce complete translations."] = "Strict : les manques sont des erreurs. Comme contrôle avant publication, pour exiger des traductions complètes.",
            ["Warn — Log a warning for each untranslated locale. Default: catches problems without blocking iteration."] = "Warn : un avertissement par locale non traduite. Par défaut : repère les problèmes sans bloquer.",
            ["Permissive — Gaps accepted silently. Use during early development when translations are not ready."] = "Permissive : les manques sont acceptés sans rien dire. Pour le début du développement, quand les traductions ne sont pas prêtes.",
            ["Leave Them"] = "Les laisser",
            ["File Tables"] = "Ranger les tables",
            ["Unity's conversion put your {0} graph table(s) together in {1}.\n\nFile them in the same folders as before, under {2}?\n\nOnly the folders change. Build All Tables also does it, for the tables your graphs use."] = "La conversion de Unity a réuni vos {0} table(s) de graphes dans {1}.\n\nLes ranger dans les mêmes dossiers qu’avant, sous {2} ?\n\nSeuls les dossiers changent. Build All Tables le fait aussi, pour les tables utilisées par vos graphes.",
            ["Graph Localization"] = "Localisation des graphes",
            ["(no adapters found)"] = "(aucun adaptateur trouvé)",
        };
    }
}
