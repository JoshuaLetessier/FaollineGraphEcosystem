# Faolline Graph Ecosystem

A modular graph-based toolkit for Unity: a headless data layer + execution runtime
(`com.faolline.graph.core`), and a set of domain packages built on top — dialogue, quests, game-flow
orchestration, save/restore, localization — all sharing the same three context primitives.

**Status**: public repo, actively developed. Not on OpenUPM; install via git URL (below).
**Requires**: Unity 6.7 (6000.7) or later.

---

## Install

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/foundation/com.faolline.foundation.installer#master
```

Then open **Window ▸ Faolline ▸ Faolline Tools** to add the other packages with one click. See
[`INSTALL.md`](docs/INSTALL.md) for the full guide (module selector, manual URLs, dependency graph, "which
package do I need").

---

## Packages

| Package | Version | What it is |
|---|---|---|
| [`com.faolline.graph.core`](packages/graph/com.faolline.graph.core/) | 0.51.0 | Base package — nodes, edges, runner, and the three context primitives (Variables / Signals / Collections) |
| [`com.faolline.localization`](packages/localization/com.faolline.localization/) | 0.17.0 | Locale tables: CSV, Unity 6.7's built-in localization or `com.unity.localization` |
| [`com.faolline.graph.localization`](packages/graph/com.faolline.graph.localization/) | 0.1.0 | Localization of graphs: per-node flags, inspector section, the texts and voices of one graph |
| [`com.faolline.accessibility`](packages/accessibility/com.faolline.accessibility/) | 0.12.0 | Player accessibility for any game (text size, opacity, high contrast, time limits, sound captions, volumes, motion, remapping, hold/toggle) — zero dependencies |
| [`com.faolline.foundation.editor`](packages/foundation/com.faolline.foundation.editor/) | 0.1.0 | Language of the editor windows, English or French — editor only, zero dependencies |
| [`com.faolline.graph.standard`](packages/graph/com.faolline.graph.standard/) | 0.22.0 | Reactive (k-of-N) and Flow (fork/join) execution engines, domain-neutral standard nodes |
| [`com.faolline.graph.dialogue`](packages/graph/com.faolline.graph.dialogue/) | 0.41.0 | Dialogue graphs — speakers, branching choices, localized text, headless playback |
| [`com.faolline.graph.gameflow`](packages/graph/com.faolline.graph.gameflow/) | 0.26.0 | The `MonoBehaviour`/scene adapter — drives a graph live in a Unity scene |
| [`com.faolline.graph.gameflow.addressables`](packages/integrations/com.faolline.graph.gameflow.addressables/) | 0.8.0 | Bridges graph.gameflow's scene loader to `com.unity.addressables` |
| [`com.faolline.graph.quest`](packages/graph/com.faolline.graph.quest/) | 0.20.0 | Quests as objective DAGs, prerequisite gating, one-shot rewards |
| [`com.faolline.graph.save`](packages/graph/com.faolline.graph.save/) | 0.12.1 | Neutral run-snapshot model + a pluggable save-store contract |
| [`com.faolline.graphsave.savesystem`](packages/integrations/com.faolline.graphsave.savesystem/) | 0.3.0 | Bridges graphsave to `com.faolline.save.core` (UnitySaveSystem) |
| [`com.faolline.graph.import`](packages/graph/com.faolline.graph.import/) | 0.9.0 | Editor-only: generates `graph.dialogue` dialogue/speaker assets from a dedicated interchange format |

Each package has its own `README.md` (usage + API) and `CHANGELOG.md` (version history).

The packages form a strict, test-enforced dependency layering (foundation → capabilities → verticals →
adapters) — see [`ARCHITECTURE.md`](docs/ARCHITECTURE.md). Consuming the ecosystem from a Clean
Architecture / DI-container game project is covered in [`INTEGRATION.md`](docs/INTEGRATION.md). Adding your
own inspector UI to the graph editor (e.g. from a downstream package) is covered in
[`EXTENSIBILITY.md`](docs/EXTENSIBILITY.md).

Internal-only (never pulled into a consumer project — see [`INSTALL.md`](docs/INSTALL.md)):
[`com.faolline.graph.starter`](packages/samples/com.faolline.graph.starter/) (template to fork for a new domain package) and
[`com.faolline.graph.sandbox`](packages/samples/com.faolline.graph.sandbox/) (graphcore integration test suite).

---

## The three context primitives

Everything a running graph reads or writes is one of three sharply distinct primitives — read
[`com.faolline.graph.core`'s README](packages/graph/com.faolline.graph.core/README.md#the-three-context-primitives) for the
full comparison, but in short:

- **Variable** — a durable, typed value that changes over time (hp, score, a flag). Governed via a
  `VariableDef` asset or a raw string key.
- **Signal** — a transient wake-event + a durable "has this ever fired" latch. The **only** primitive that
  can resume a parked node. Governed via a `SignalDef` asset or a raw string.
- **Collection** — a durable named set of items, each with a quantity (inventory, visited rooms). Governed
  via `CollectionDef`/`CollectionEntry` assets or raw strings.

Mixing these up is the most common early mistake — a Variable write is *quiet* (nothing reacts unless
something subscribed), a Signal write can *wake a parked node*. The split is deliberate, not incidental.

---

## Authoring paths

1. **Code-first (builders)** — fluent `GraphNodeBuilder` / `QuestBuilder` / dialogue builder APIs. Best for
   tests, procedural content, CI.
2. **Asset editor (visual)** — build graph assets in the **Graph Editor** window (**Window ▸ Faolline ▸ Graph Editor**, one
   tab per graph). Best
   for designers and narrative content.
3. **Hybrid** — author a graph asset, then manipulate it from code at runtime. Works naturally since every
   graph is a `ScriptableObject`.

---

## Repository layout

This repository is rooted at `Assets/FaollineGraphEcosystem` (a Unity project's asset folder) — each
`com.faolline.*` directory is an independent UPM package with its own `package.json`, `README.md`, and
`CHANGELOG.md`. `specs/`, `.specify/`, and `memory/` are development-only (spec-kit design docs and
project notes) and are never pulled into a consumer project.
