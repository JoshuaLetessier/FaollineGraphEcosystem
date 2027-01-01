using System.Collections.Generic;
using Faolline.GraphLogging.Editor;

namespace Faolline.GraphGameFlow.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphGameFlowFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Add Choice"] = "Ajouter un choix",
            ["Choices"] = "Choix",
            ["Inherit Parent Context"] = "Hériter du contexte",
            ["Cycle refused: {0}"] = "Cycle refusé : {0}",
            ["Target Graph"] = "Graphe cible",
            ["SubGraph"] = "Sous-graphe",
            ["Semantic label to distinguish End nodes sharing the same End Reason (e.g. \"persuaded\", \"rejected\"). Surfaced in EndStep so the consumer can branch on the outcome."] = "Nom qui distingue les nœuds End de même raison de fin (par exemple « convaincu », « refusé »). Transmis dans EndStep pour que le jeu choisisse selon l’issue.",
            ["Outcome Label"] = "Nom d’issue",
            ["End Reason"] = "Raison de fin",
            ["End"] = "Fin",
            ["Wait Duration"] = "Durée d’attente",
            ["Await Any Of (OR)"] = "Un de ces signaux (OU)",
            ["Await Signal (raw)"] = "Signal attendu (brut)",
            ["Await Signal (asset)"] = "Signal attendu (asset)",
            ["Flow"] = "Flux",
            ["Additive — loads this scene on top of the current one(s); nothing is unloaded."] = "Additive : charge cette scène par-dessus les autres ; rien n’est déchargé.",
            ["Single — replaces the current scene(s) with this one."] = "Single : remplace les scènes en cours par celle-ci.",
            ["Mode"] = "Mode",
            ["Make this scene the ACTIVE scene once it finishes loading (its lighting/fog settings apply; new objects parent into it)."] = "Fait de cette scène la scène ACTIVE une fois chargée (son éclairage et son brouillard s’appliquent ; les nouveaux objets y vont).",
            ["Set Active On Load"] = "Activer à l’arrivée",
            ["Mark as {0}"] = "Marquer comme {0}",
            ["'{0}' is a project scene but not yet a {1} entry."] = "« {0} » est une scène du projet, mais pas encore une entrée {1}.",
            ["Current value \"{0}\" matches no registered {1} entry."] = "La valeur actuelle « {0} » ne correspond à aucune entrée {1} enregistrée.",
            ["Add to Build Settings"] = "Ajouter aux Build Settings",
            ["Scene '{0}' is not in Build Settings — at runtime the loader will log an error and skip it (the flow continues). Add it to actually load the scene."] = "La scène « {0} » n’est pas dans les Build Settings : en jeu, le chargeur signale une erreur et la saute (le flux continue). Ajoutez-la pour qu’elle se charge.",
            ["Current value \"{0}\" matches no project scene."] = "La valeur actuelle « {0} » ne correspond à aucune scène du projet.",
            ["Scene"] = "Scène",
            ["Scene Name"] = "Nom de la scène",
            ["No scenes in the project yet — create a scene, then pick it here."] = "Aucune scène dans le projet : créez-en une, puis choisissez-la ici.",
            ["Unloads an ADDITIVELY loaded scene. Unity cannot unload the last remaining scene — at runtime the loader logs an error and skips it (the flow continues)."] = "Décharge une scène chargée en ADDITIF. Unity ne peut pas décharger la dernière scène : en jeu, le chargeur signale une erreur et la saute (le flux continue).",
            ["not promoted"] = "non promu",
            ["No graph key source registered — install an adapter (e.g. com.faolline.graphgameflow.addressables) to promote graphs to keys."] = "Aucune source de clés de graphes : installez un adaptateur (par exemple com.faolline.graphgameflow.addressables) pour donner des clés aux graphes.",
            ["Graph Key Registry"] = "Registre des clés de graphes",
            ["⏸ Waiting: {0}"] = "⏸ Attente : {0}",
            ["⏸ Choice: {0}"] = "⏸ Choix : {0}",
            ["No scene loaded"] = "Aucune scène chargée",
            ["Scenes: "] = "Scènes : ",
            ["Continue to run on."] = "Continuez pour avancer.",
            ["Ended: {0}"] = "Terminé : {0}",
            ["Stuck: no valid branch from this node, or an entry condition failed."] = "Bloqué : aucune branche valide depuis ce nœud, ou une condition d’entrée a échoué.",
            ["Aborted after {0} steps: possible infinite loop."] = "Interrompu après {0} étapes : boucle infinie possible.",
            ["{0}   (start values: {1})"] = "{0}   (valeurs de départ : {1})",
            ["Cycle detected: the run cannot start."] = "Cycle détecté : l’exécution ne peut pas démarrer.",
            ["Add a Start node and save before running."] = "Ajoutez un nœud Start et enregistrez avant de lancer.",
            ["No Start node: add one and save before running."] = "Pas de nœud Start : ajoutez-en un et enregistrez avant de lancer.",
            ["No graph loaded."] = "Aucun graphe chargé.",
            [" (node {0})"] = " (nœud {0})",
            ["Validate"] = "Valider",
            ["Run this flow here, without Play (\"à sec\"): scene loads are simulated, the Run panel shows each step and the canvas follows the run."] = "Joue ce flux ici, sans Play (à sec) : les chargements de scènes sont simulés, le panneau d’exécution montre chaque étape et le canevas suit.",
            ["▶ Run"] = "▶ Lancer",
            ["{0} Key"] = "Clé {0}",
        };
    }
}
