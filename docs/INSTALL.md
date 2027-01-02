# Installing the Faolline Graph Ecosystem

The ecosystem ships as separate UPM packages. A consuming project only ever gets the packages it
installs (plus their declared dependencies) — the sample/verification packages
(`com.faolline.graph.starter`, `com.faolline.graph.sandbox`) and the dev folders (`specs/`, `.specify/`,
`memory/`, `.claude/`) are never pulled into a consumer project.

Requires **Unity 6.7 (6000.7) or later**. For an older Unity, use tag `v1.8.2`.

## Recommended: the module selector

1. Install the installer once — **Package Manager ▸ + ▸ Add package from git URL**:
   ```
   https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/foundation/com.faolline.foundation.installer#master
   ```
   For a reproducible install (recommended once you're building against the ecosystem rather than just
   trying it), use a tag instead of `#master` — e.g. `...?path=/packages/foundation/com.faolline.foundation.installer#v2.0.0`.
2. Open **Window ▸ Faolline ▸ Faolline Tools**.
3. Tick the packages you want (e.g. *Graph Dialogue System*) and click **Apply**. Dependencies are
   added automatically; UPM rewrites your `manifest.json` for you. Un-tick + Apply to remove.

The offered list is the whitelist in
`com.faolline.foundation.installer/Editor/FaollineModules.json` — samples/tests are deliberately not listed.
Every module the selector adds is pinned to whatever ref `com.faolline.graph.core` was itself actually
installed at (read back from its resolved package id) — so once step 1 uses a tag, every module ticked in
step 3 follows the same tag automatically, not the `master` this file shows as the bootstrap default. The
window's status line names the ref it's about to use before you click Apply.

## Manual alternative (no selector)

Add the git URLs you need directly (UPM does **not** auto-resolve git dependencies, so add every package
you need, dependencies included):

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.core#master
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/localization/com.faolline.localization#master
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.localization#master
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.dialogue#master
```

Pin `#master` to a tag (e.g. `#v0.1.0`) for reproducible installs.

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
