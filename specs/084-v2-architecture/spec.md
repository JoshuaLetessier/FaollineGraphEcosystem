# 084 — Architecture de la v2 : Faolline Tools for Unity

**État : validé le 1er janvier 2027.** Le travail avance étape par étape : chaque étape est annoncée, faite, montrée,
puis validée avant d'être commitée.

## 1. But

Publier une v2 qui :

- range les paquets par domaine, pour ajouter un outil sans toucher aux autres ;
- intègre [UnitySaveSystem](https://github.com/JoshuaLetessier/UnitySaveSystem) dans le dépôt ;
- corrige les constats des audits du 31 décembre ;
- termine l'accessibilité et les voix de la ROADMAP.

Les ruptures de compatibilité sont acceptées, en une seule fois. Les assets et les sauvegardes d'un projet v1 doivent
rester lisibles.

## 2. Arborescence

Dépôt `FaollineToolsForUnity`, affiché « Faolline Tools for Unity », licence MIT.

```
packages/
  foundation/      editor, installer
  accessibility/   accessibility
  localization/    localization
  save/            core, json, playerprefs
  graph/           core, standard, quest, dialogue, gameflow, import, save, localization
  integrations/    graph.gameflow.addressables
  samples/         graph.starter, graph.sandbox
dev-project/       projet Unity qui référence les paquets par chemin "file:"
docs/
specs/
```

### Règle de dépendance

Une couche ne dépend que des couches à sa gauche. Aucun cycle.

```
foundation  ←  accessibility, localization, save  ←  graph  ←  integrations  ←  samples
```

- `accessibility`, `localization` et `save` ne se connaissent pas entre eux.
- Un outil de `graph/` peut dépendre d'un outil de la couche précédente (`graph.dialogue` utilise l'accessibilité et la
  localisation).
- Ce qui relie un outil au graphe sans être nécessaire à l'un des deux va dans `integrations/`.
- `graph.save` et `graph.localization` restent dans `graph/` : d'autres outils du graphe en dépendent (`graph.gameflow` a
  besoin de `graph.save`).
- Pendant la transition, le pont `graphsave.savesystem` est dans `integrations/`. Il disparaît au lot 2.

Un test vérifie cette règle, comme le fait aujourd'hui `DependencyMatrixTests`.

## 3. Paquets et noms

Identifiants `com.faolline.<domaine>.<outil>`. Le nom d'assembly suit l'identifiant.

| v1 | v2 | Espace de noms v2 |
|---|---|---|
| (code dupliqué : traduction, préférences) | `com.faolline.foundation.editor` | `Faolline.EditorTools` |
| (sélecteurs de modules) | `com.faolline.foundation.installer` | `Faolline.Installer` |
| `accessibility` | `com.faolline.accessibility` (inchangé) | `Faolline.Accessibility` |
| `graphlocalization` | `com.faolline.localization` | `Faolline.Localization` |
| `savesystem.core` | `com.faolline.save.core` | `Faolline.Save` |
| `savesystem.json` | `com.faolline.save.json` | `Faolline.Save.Json` |
| `savesystem.playerprefs` | `com.faolline.save.playerprefs` | `Faolline.Save.Prefs` (`PlayerPrefs` masquerait la classe d'Unity) |
| `graphcore` | `com.faolline.graph.core` | `Faolline.Graph` |
| `graphstandard` | `com.faolline.graph.standard` | `Faolline.Graph.Standard` |
| `graphquest` | `com.faolline.graph.quest` | `Faolline.Graph.Quest` |
| `graphdialoguesystem` | `com.faolline.graph.dialogue` | `Faolline.Graph.Dialogue` |
| `graphgameflow` | `com.faolline.graph.gameflow` | `Faolline.Graph.GameFlow` |
| `graphimport` | `com.faolline.graph.import` | `Faolline.Graph.Import` |
| `graphsave` + `graphsave.savesystem` | `com.faolline.graph.save` | `Faolline.Graph.Save` |
| parties « graphe » de `graphlocalization` | `com.faolline.graph.localization` | `Faolline.Graph.Localization` |
| `graphgameflow.addressables` | `com.faolline.graph.gameflow.addressables` | `Faolline.Graph.GameFlow.Addressables` |
| `starterGraph` | `com.faolline.graph.starter` | `Faolline.Graph.Starter` |
| `graphTest` | `com.faolline.graph.sandbox` | `Faolline.Graph.Sandbox` |

`graphlogging` est **supprimé** (décision du 1er janvier 2027) : les messages vont dans la console Unity avec le même
préfixe, un avertissement qui se répète ne sort qu'une fois par cause, et un projet v1 supprime son asset
`GraphLoggingSettings`.

## 4. Versions et distribution

- **Une seule version pour tous les paquets**, un seul tag (`v2.0.0`). Les versions minimales entre paquets sont
  toujours égales à cette version, et un test le vérifie. Les planchers périmés, revenus plusieurs fois en v1,
  disparaissent.
- Unity `6000.7` partout.
- Installation par URL git, comme aujourd'hui. UPM ne résout pas les dépendances git entre paquets : `installer` ajoute
  au `manifest.json` le paquet choisi **et toutes ses dépendances**, au même tag. La doc donne aussi les entrées à copier
  à la main. Une publication sur OpenUPM reste possible plus tard.
- Les URL n'utilisent plus `#master`.

## 5. Sauvegarde

C'est le point le plus risqué : l'audit trouve des **pertes de données**.

| Constat vérifié en v1 | Règle en v2 |
|---|---|
| Deux types enregistrés sous la même clé écrivent le même fichier, ou la même préférence | Un espace de stockage par type, avec un nom **stable déclaré par le jeu** (pas le nom C#, qui peut changer) |
| `DeleteAll` en PlayerPrefs efface toutes les préférences du jeu | Un backend ne supprime et ne liste que ce qu'il a écrit |
| Écriture non atomique | Fichier temporaire, puis remplacement avec copie de secours `.bak` |
| Échec, annulation et corruption passent pour un succès ou une absence | `TrySave` / `TryLoad` renvoient un résultat qui distingue : absent, corrompu, échec d'écriture |
| Le backend qui lève une exception arrête les autres | Tous les backends sont tentés, les échecs sont rapportés |

- `graph.save` n'a plus de stockage à lui : il produit le snapshot et le confie à `save`.
- Les sauvegardes écrites en v1, par `graphsave` et par UnitySaveSystem, sont lues par la v2. Un test le vérifie sur des
  fichiers produits par la v1.
- **Avant correction, ne pas lancer les tests de UnitySaveSystem dans un projet qui compte** : le test PlayerPrefs
  appelle `PlayerPrefs.DeleteAll()`, et les tests JSON écrivent dans le vrai dossier `persistentDataPath/Saves`.

## 6. Compatibilité avec un projet v1

- Les fichiers sont déplacés avec leurs `.meta` : les GUID ne changent pas, donc les références aux scripts et aux assets
  tiennent.
- Les nœuds, liens et choix des graphes sont en `[SerializeReference]` : l'asset enregistre le nom de classe, l'espace de
  noms et l'assembly. **Chaque type concerné reçoit `[MovedFrom]`.**
- Le champ renommé `_parameter` → `_variable` reçoit `[FormerlySerializedAs]`.
- Les noms de types enregistrés en texte (réglages de localisation) sont migrés.
- Les préférences d'éditeur gardent leurs clés.
- Le code du jeu doit changer ses `using` et ses références d'assembly : un guide de migration les liste.
- Preuve exigée : des graphes créés en v1, versionnés comme données de test, s'ouvrent en v2 sans rien perdre.

## 7. Lots

Chaque lot a sa propre spec et se termine avec tous les tests verts.

1. **Déplacement et renommage.** Nouvelle arborescence, intégration de la sauvegarde avec son historique, `[MovedFrom]`,
   licence, installateur, CI qui installe les paquets comme un utilisateur et compile un player. Aucun changement de
   comportement.
2. **Sauvegarde** (section 5).
3. **Bugs de l'audit**, chacun avec son test d'abord.
4. **Changements d'API** : arrêt d'un runner, résultats au lieu d'échecs silencieux, clés de quête, code commun dans
   `foundation.editor`, retrait du mode CSV (voir ci-dessous).
5. **ROADMAP** : lecteur d'écran, son mono, journal « où j'en suis », voix sur les choix, import des voix par lot,
   préchargement des voix. Le panneau des voix liste aussi les choix, pour écrire leur texte sans passer par les
   fenêtres de Unity.
6. **Publication** : documentation, guide de migration, essai sur un projet v1 réel, tag `v2.0.0`.

**Retrait du mode CSV** (ajouté le 1er janvier 2027). La localisation est intégrée à Unity 6.7, version minimale de la
v2, et le panneau des voix ne fonctionne pas en CSV.

- Les textes du jeu ne sont plus stockés ni lus dans des fichiers CSV : ils sont dans les tables de Unity.
- L'import et l'export CSV pour les traducteurs restent.
- CSV est le réglage par défaut en v1 : une conversion verse les traductions des fichiers CSV dans les tables, vérifiée
  sur des données v1.
- Question ouverte : garder ou non le support de l'ancien système du package `com.unity.localization` (projets pas
  encore convertis au système natif). Le package lui-même reste utile au système natif, notamment pour charger les
  contenus par Addressables.

Les constats mineurs des audits sont traités dans le lot qui touche leur paquet. Chacun finit corrigé, ou refusé avec sa
raison.

## 8. Organisation du travail

- Branche `v2`. `master` reste la v1, pour que les projets installés sur `#master` continuent de fonctionner.
- La `v2` se travaille dans un **clone séparé, hors de `Assets/`**. Le dossier actuel reste sur `master`.
- Les specs 082 et 083, fusionnées mais non publiées, font partie de la v2.

## 9. Hors périmètre de la v2

Outil d'écriture de dialogues externe, indices progressifs en graphes, portée des signaux entre sous-graphes,
expressions des personnages chargées à la demande, tableau de bord des logs.
