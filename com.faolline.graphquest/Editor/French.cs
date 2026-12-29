using System.Collections.Generic;
using Faolline.GraphLogging.Editor;

namespace Faolline.GraphQuest.Editor
{
    /// <summary>The French of this assembly's texts.</summary>
    internal sealed class GraphQuestFrench : IFrenchTexts
    {
        public IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
        {
            ["Completion Threshold"] = "Seuil d’achèvement",
            ["Completion Rule"] = "Règle d’achèvement",
            ["Completion Reward"] = "Récompense de fin",
            ["Unlock Condition"] = "Condition de déblocage",
            ["Description"] = "Description",
            ["Display Name"] = "Nom affiché",
            ["Quest Id (stable; referenced by UnlockAfter / QuestCompletedCondition)"] = "Identifiant de quête (stable ; utilisé par UnlockAfter / QuestCompletedCondition)",
            ["Quest"] = "Quête",
            ["Hide from Player"] = "Caché au joueur",
            ["Progress Target"] = "Cible de progression",
            ["Progress Collection"] = "Collection de progression",
            ["Reward"] = "Récompense",
            ["Fail Condition"] = "Condition d’échec",
            ["Completion Condition"] = "Condition d’achèvement",
            ["Time Limit (s, 0 = none)"] = "Limite de temps (s, 0 = aucune)",
            ["Required Prereqs (-1 = all)"] = "Prérequis requis (-1 = tous)",
            ["Required"] = "Obligatoire",
            ["Objective"] = "Objectif",
            ["{0} of {1} required objective(s) completed. Click an active objective to complete it by hand."] = "{0} objectif(s) obligatoire(s) sur {1} accompli(s). Cliquez sur un objectif actif pour l’accomplir à la main.",
            ["   (start values: {0})"] = "   (valeurs de départ : {0})",
            ["▶ Quest {0}"] = "▶ Quête {0}",
            ["Reward: {0}"] = "Récompense : {0}",
            ["Quest → {0}"] = "Quête → {0}",
            ["No quest loaded."] = "Aucune quête chargée.",
            ["Evaluate this quest here, without Play: the canvas shows each objective's state, the Run panel lists them, and the Context tab changes the values their conditions read."] = "Évalue la quête ici, sans Play : le canevas montre l’état de chaque objectif, le panneau d’exécution les liste, et l’onglet Contexte change les valeurs que leurs conditions lisent.",
            ["▶ Run"] = "▶ Lancer",
        };
    }
}
