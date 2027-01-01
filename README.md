# Faolline Graph Ecosystem

A modular graph-based toolkit for Unity: a headless data layer + execution runtime
(`com.faolline.graphcore`), and a set of domain packages built on top — dialogue, quests, game-flow
orchestration, save/restore, localization — all sharing the same three context primitives.

**Status**: public repo, actively developed. Not on OpenUPM; install via git URL (below).
**Requires**: Unity 6.7 (6000.7) or later.

---

## Install

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graphcore#master
```

Then open **Window ▸ Faolline ▸ Graph Ecosystem Modules** to add the other packages with one click. See
[`INSTALL.md`](docs/INSTALL.md) for the full guide (module selector, manual URLs, dependency graph, "which
package do I need").

---

## Packages

| Package | Version | What it is |
|---|---|---|
| [`com.faolline.graphcore`](packages/graph/com.faolline.graphcore/) | 0.51.0 | Base package — nodes, edges, runner, and the three context primitives (Variables / Signals / Collections) |
| [`com.faolline.graphlocalization`](packages/localization/com.faolline.graphlocalization/) | 0.17.0 | Locale tables: CSV, Unity 6.7's built-in localization or `com.unity.localization` |
| [`com.faolline.accessibility`](packages/accessibility/com.faolline.accessibility/) | 0.12.0 | Player accessibility for any game (text size, opacity, high contrast, time limits, sound captions, volumes, motion, remapping, hold/toggle) — zero dependencies |
| [`com.faolline.foundation.editor`](packages/foundation/com.faolline.foundation.editor/) | 0.1.0 | Language of the editor windows, English or French — editor only, zero dependencies |
| [`com.faolline.graphlogging`](packages/foundation/com.faolline.graphlogging/) | 0.5.0 | Shared, category-based `Logging.Info/Report/Warning/Error` facade — zero dependencies, adoptable by any package |
| [`com.faolline.graphstandard`](packages/graph/com.faolline.graphstandard/) | 0.22.0 | Reactive (k-of-N) and Flow (fork/join) execution engines, domain-neutral standard nodes |
| [`com.faolline.graphdialoguesystem`](packages/graph/com.faolline.graphdialoguesystem/) | 0.41.0 | Dialogue graphs — speakers, branching choices, localized text, headless playback |
| [`com.faolline.graphgameflow`](packages/graph/com.faolline.graphgameflow/) | 0.26.0 | The `MonoBehaviour`/scene adapter — drives a graph live in a Unity scene |
| [`com.faolline.graphgameflow.addressables`](packages/integrations/com.faolline.graphgameflow.addressables/) | 0.8.0 | Bridges graphgameflow's scene loader to `com.unity.addressables` |
| [`com.faolline.graphquest`](packages/graph/com.faolline.graphquest/) | 0.20.0 | Quests as objective DAGs, prerequisite gating, one-shot rewards |
| [`com.faolline.graphsave`](packages/graph/com.faolline.graphsave/) | 0.12.1 | Neutral run-snapshot model + a pluggable save-store contract |
| [`com.faolline.graphsave.savesystem`](packages/integrations/com.faolline.graphsave.savesystem/) | 0.3.0 | Bridges graphsave to `com.faolline.savesystem.core` (UnitySaveSystem) |
| [`com.faolline.graphimport`](packages/graph/com.faolline.graphimport/) | 0.9.0 | Editor-only: generates `graphdialoguesystem` dialogue/speaker assets from a dedicated interchange format |

Each package has its own `README.md` (usage + API) and `CHANGELOG.md` (version history).

The packages form a strict, test-enforced dependency layering (foundation → capabilities → verticals →
adapters) — see [`ARCHITECTURE.md`](docs/ARCHITECTURE.md). Consuming the ecosystem from a Clean
Architecture / DI-container game project is covered in [`INTEGRATION.md`](docs/INTEGRATION.md). Adding your
own inspector UI to the graph editor (e.g. from a downstream package) is covered in
[`EXTENSIBILITY.md`](docs/EXTENSIBILITY.md).

Internal-only (never pulled into a consumer project — see [`INSTALL.md`](docs/INSTALL.md)):
[`com.faolline.startergraph`](packages/samples/com.faolline.startergraph/) (template to fork for a new domain package) and
[`com.faolline.graphtest`](packages/samples/com.faolline.graphtest/) (graphcore integration test suite).

---

## The three context primitives

Everything a running graph reads or writes is one of three sharply distinct primitives — read
[`com.faolline.graphcore`'s README](packages/graph/com.faolline.graphcore/README.md#the-three-context-primitives) for the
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
