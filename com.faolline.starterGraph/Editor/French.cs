using System.Collections.Generic;
using Faolline.GraphLogging.Editor;

namespace Faolline.StarterGraph.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class StarterGraphFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Label: {0}"] = "Libellé : {0}",
            ["Label"] = "Libellé",
            ["(no _label property found)"] = "(propriété _label introuvable)",
            ["Add Choice"] = "Ajouter un choix",
            ["Choices"] = "Choix",
            ["Ended: {0}"] = "Terminé : {0}",
            ["■ Ended: {0}."] = "■ Terminé : {0}.",
            ["Aborted after {0} steps: possible infinite loop."] = "Interrompu après {0} étapes : boucle infinie possible.",
            ["⚠ Aborted after {0} steps: possible infinite loop."] = "⚠ Interrompu après {0} étapes : boucle infinie possible.",
            ["Stuck: no valid outgoing edge, or an entry condition failed."] = "Bloqué : aucun lien sortant valide, ou une condition d’entrée a échoué.",
            ["⚠ Stuck: no valid outgoing edge, or an entry condition failed."] = "⚠ Bloqué : aucun lien sortant valide, ou une condition d’entrée a échoué.",
            ["⏸ Waiting: {0}."] = "⏸ Attente : {0}.",
            ["⏸ Choice: {0} option(s), pick one with Choose."] = "⏸ Choix : {0} option(s), choisissez avec Choose.",
            ["Stuck at a choice: no choice passes its condition."] = "Bloqué sur un choix : aucun choix ne remplit sa condition.",
            ["⚠ Stuck at a choice: no choice passes its condition (or none defined)."] = "⚠ Bloqué sur un choix : aucun choix ne remplit sa condition (ou aucun n’est défini).",
            ["Nothing to continue: the run has ended. Use GoBack first."] = "Rien à continuer : l’exécution est terminée. Reculez d’abord.",
            ["⏸ Paused at a choice: use Choose."] = "⏸ En pause sur un choix : utilisez Choose.",
            ["No session: click Run first."] = "Aucune session : cliquez d’abord sur Lancer.",
            ["Not at a choice."] = "Pas sur un choix.",
            ["{0}   (start values: {1})"] = "{0}   (valeurs de départ : {1})",
            ["Add a Start node and save before running."] = "Ajoutez un nœud Start et enregistrez avant de lancer.",
            ["No Start node: add one and save before running."] = "Pas de nœud Start : ajoutez-en un et enregistrez avant de lancer.",
            ["No graph loaded."] = "Aucun graphe chargé.",
            ["⏮ Back at checkpoint {0}."] = "⏮ Revenu au point de contrôle {0}.",
            ["⏮ No checkpoint in the history."] = "⏮ Aucun point de contrôle dans l’historique.",
            ["← Back at {0}."] = "← Revenu à {0}.",
            ["← Nothing to go back to."] = "← Impossible de reculer.",
            ["Run this graph here, without Play: the Run panel opens below the canvas and the canvas follows the run."] = "Exécute ce graphe ici, sans Play : le panneau d’exécution s’ouvre sous le canevas et le canevas suit.",
            ["▶ Run"] = "▶ Lancer",
        };
    }
}
