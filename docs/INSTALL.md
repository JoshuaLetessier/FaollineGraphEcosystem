# Installing the Faolline Graph Ecosystem

The ecosystem ships as separate UPM packages. A consuming project only ever gets the packages it
installs (plus their declared dependencies) — the sample/verification packages
(`com.faolline.graph.starter`, `com.faolline.graph.sandbox`) and the dev folders (`specs/`, `.specify/`,
`memory/`, `.claude/`) are never pulled into a consumer project.

Requires **Unity 6.7 (6000.7) or later**. For an older Unity, use tag `v1.8.2`.

## Recommended: the installer

1. Install the installer once: **Package Manager ▸ + ▸ Add package from git URL**:
   ```
   https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/foundation/com.faolline.foundation.installer#v2.0.0
   ```
2. Open **Window ▸ Faolline ▸ Faolline Tools**.
3. Tick the packages you want (e.g. *Graph Dialogue System*) and click **Apply**. Everything a ticked package
   depends on is added with it; UPM rewrites your `manifest.json` for you. Un-tick + Apply to remove.

Every package is added from the repository and the tag of the installer itself. **Apply** does not touch the packages
already installed: one that is on another tag, branch or commit is named on its row. To upgrade, change the
installer's tag, then click **Align All**. Without `#tag` in its URL, the installer pins the others to
the exact commit it was taken from. An installer that was not added by git URL (local copy) adds nothing.

The offered list is `com.faolline.foundation.installer/Editor/FaollineModules.json`; samples are not listed.

## Manual alternative (no installer)

UPM does **not** resolve git dependencies between packages: add to the `dependencies` of `Packages/manifest.json`
the packages you want **and everything they depend on** (see the graph below), all at the same tag. Every entry:

```json
"com.faolline.accessibility": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/accessibility/com.faolline.accessibility#v2.0.0",
"com.faolline.foundation.editor": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/foundation/com.faolline.foundation.editor#v2.0.0",
"com.faolline.graph.core": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.core#v2.0.0",
"com.faolline.graph.dialogue": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.dialogue#v2.0.0",
"com.faolline.graph.gameflow": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.gameflow#v2.0.0",
"com.faolline.graph.gameflow.addressables": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/integrations/com.faolline.graph.gameflow.addressables#v2.0.0",
"com.faolline.graph.import": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.import#v2.0.0",
"com.faolline.graph.localization": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.localization#v2.0.0",
"com.faolline.graph.quest": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.quest#v2.0.0",
"com.faolline.graph.save": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.save#v2.0.0",
"com.faolline.graph.standard": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.standard#v2.0.0",
"com.faolline.graphsave.savesystem": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/integrations/com.faolline.graphsave.savesystem#v2.0.0",
"com.faolline.localization": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/localization/com.faolline.localization#v2.0.0",
"com.faolline.save.core": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/save/com.faolline.save.core#v2.0.0",
"com.faolline.save.json": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/save/com.faolline.save.json#v2.0.0",
"com.faolline.save.playerprefs": "https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/save/com.faolline.save.playerprefs#v2.0.0"
```

## Package dependency graph

```
com.faolline.accessibility         (no deps)               — player reading comfort, usable without graphs
com.faolline.foundation.editor     (no deps)               — language of the editor windows; the packages with windows need it
com.faolline.graph.core             → foundation.editor      — nodes, edges, runner, context
com.faolline.localization     → foundation.editor      — locale tables, CSV/Unity provider
com.faolline.graph.localization    → graphcore, localization — localization of graphs
com.faolline.graph.standard         → graphcore              — reactive/flow engines, collections
com.faolline.graph.dialogue   → graphcore, graph.localization, localization, accessibility — dialogue graph, speakers, UI
com.faolline.graph.gameflow         → graphcore, graphsave   — scene driver, triggers, scene loader
com.faolline.graph.gameflow.addressables → graph.gameflow, com.unity.addressables — Addressables scene loader bridge
com.faolline.graph.quest            → graphcore, graphstandard, graph.localization, localization — quest DAG, journal
com.faolline.graph.save             → graphcore              — snapshot persistence (neutral)
com.faolline.graphsave.savesystem  → graphsave, save.core — UnitySaveSystem bridge
com.faolline.graph.import           → graphcore, graphstandard, graph.dialogue — Editor-only asset generation
```

Internal / not distributed:

```
com.faolline.graph.starter          → graphcore — minimal template (fork this)
com.faolline.graph.sandbox             → graph.starter, graphcore, graphstandard — integration tests, sandbox, dependency guard
```

## Which package do I need?

| I want to…                                    | Install                                     |
|------------------------------------------------|----------------------------------------------|
| Build and run any graph (nodes, edges, runner) | `graph.core`                                  |
| Localize node text / speaker names             | `graph.localization`                         |
| Write dialogue trees with speakers & choices   | `graph.dialogue` (pulls graphcore + loc + accessibility) |
| Let the player size any text of your game      | `accessibility`                              |
| Drive a game flow from a scene (driver, triggers) | `graph.gameflow`                           |
| Load scenes by Addressable key instead of Build Settings | `graph.gameflow.addressables` (needs `com.unity.addressables`) |
| Use reactive (k-of-N) or flow (fork/join) engines | `graph.standard`                           |
| Model quests as objective DAGs with rewards    | `graph.quest` (pulls standard + loc)          |
| Save / restore a running graph                 | `graph.save` (+ `graphsave.savesystem` for UnitySaveSystem) |
| Generate dialogue/speaker assets from an external interchange file (Editor-only, not for gameplay) | `graph.import` (pulls graphcore + graphstandard + graph.dialogue) |

## Authoring paths

The ecosystem supports three ways to author graphs:

1. **Code-first (builders)** — construct graphs programmatically with the fluent `GraphNodeBuilder` /
   `QuestBuilder` / dialogue builder APIs. Best for tests, procedural content, and CI pipelines.
2. **Asset editor (visual)** — create graph assets and edit them in the **Graph Editor** window
   (**Window ▸ Faolline ▸ Graph Editor**, or double-click a graph asset — one tab per graph). Best for designers and narrative content.
3. **Hybrid** — create a graph asset in the editor, then manipulate it from code at runtime
   (e.g. inject nodes, read parameters). Works naturally — assets are ScriptableObjects.
