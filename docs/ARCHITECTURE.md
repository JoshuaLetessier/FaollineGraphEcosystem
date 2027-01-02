# Architecture — tiers & dependency rules

This document names the layering that already exists in the ecosystem so it can be enforced, reviewed
against, and taught. The vocabulary here is normative: new packages and new asmdef references must fit
one of these tiers, and the whole matrix is locked by an automated test (see
[Enforcement](#enforcement)).

## The tiers

```
        T0 · Foundation        graphcore.Runtime.Core   localization
                                   ▲                          ▲
                               graphcore.Runtime              │
                                   ▲                    ▲     │
        T1 · Capabilities      graphstandard  graphsave │   graph.localization (→ localization)
                                   ▲             ▲      │
        T2 · Verticals         graphquest   graph.gameflow   graph.dialogue
                                                                 ▲
        T3 · Adapters          graphsave.savesystem   gameflow.addressables   *.Localization.Unity   dialoguesystem.UI
                               (→ UnitySaveSystem)    (→ com.unity.addressables)  (→ Unity.Localization) (→ TMP/UGUI/Input)

        T4 · Generation         graph.import   (Editor-only asset generation — reads T2 verticals' own
        tooling                                builder APIs to AUTHOR assets; never referenced BY a
                                                vertical, never runs at gameplay time)

        Dev tooling            graph.sandbox · graph.starter        (never shipped to consumers)
```

`accessibility` is a second zero-dependency leaf: player reading comfort, with no reference to the ecosystem so that
any game can use it alone. Its uGUI assembly compiles only with `com.unity.ugui`. The editor language (`Tr`, one `French.cs` per package) lives in `com.faolline.foundation.editor` (editor only, no dependencies), which every package with editor windows requires;
`accessibility` has its own copy. Its editor assemblies hold the accessibility audit, which other
packages extend: `localization` through an assembly compiled only when accessibility is there, so that it does not
depend on it. `graph.dialogue/UI` uses it.

There is no logging package: messages go to the Unity console, prefixed with their lib (`[GraphCore] …`). A warning whose
cause comes back every frame, evaluation or input is printed once (`GraphWarnings.Once`, `LocalizationWarnings.Once`).
No message is logged for a normal runtime event.

`graph.core` is two Runtime assemblies, not one: `graph.core.Runtime.Core` is a `noEngineReferences` leaf (zero
UnityEngine usage, checkable by the compiler, not just convention) carrying the pure-C# run-state model
(`BaseContext`, `SignalArgs`, the extensible `BaseContextTypeRegistry`/`GraphLog` seams); `graph.core.Runtime`
is the Unity engine layer above it — nodes, actions, conditions, the runner, and every ScriptableObject
asset type (`BaseGraph`, `BaseAction`, `BaseCondition`, `SignalDef`, `VariableDef`, `CollectionDef`).
Everything downstream references both (see `DependencyMatrixTests.Allowed`); nothing outside graphcore
itself is expected to reference `Runtime.Core` alone today. This is a deliberately narrow slice — see
`clean-architecture-research` history for why the runner and the asset/authoring model were NOT pulled into
Core (their own coupling to ScriptableObject types runs too deep to be worth resolving for this project).

| Tier | Members | May depend on | Never |
|---|---|---|---|
| **T0 · Foundation** | `graph.core.Runtime.Core`, `graph.core.Runtime`, `localization` | `graph.core.Runtime` → `graph.core.Runtime.Core`; `localization` and `graph.core.Runtime.Core`: nothing (zero asmdef references) | anything outside that |
| **T1 · Capabilities** | `graph.standard`, `graph.save`, `graph.localization` | T0 | each other, T2+ |
| **T2 · Verticals** | `graph.dialogue`, `graph.quest`, `graph.gameflow` | T0, T1 | **another vertical**, external packages |
| **T3 · Adapters** | `graphsave.savesystem`, `graph.gameflow.addressables`; the `Localization.Unity`, `Localization.BuiltIn` and `UI` sub-assemblies | the package they adapt + **one** external dependency family | other adapters |
| **T4 · Generation tooling** | `graph.import` | T0, T1, **any number of T2 verticals** (Editor-only) | being referenced BY a T0–T3 assembly (one-way: tooling depends on verticals, never the reverse); doing anything at gameplay/runtime |
| **Dev tooling** | `graph.sandbox`, `graph.starter` | T0, T1; `graph.sandbox` also references `graph.starter` (its suite runs on the template's graph, window, view and inspector) | being installed in a consumer project |

Tier definitions:

- **Foundation** — the substrate everyone shares. `graph.core.Runtime` owns nodes, edges, the runner, and
  the graph/def assets; its only dependency is `graph.core.Runtime.Core` (the engine-agnostic run-state
  primitives — `BaseContext`, signals, `noEngineReferences: true`). `localization` is likewise a
  leaf (locale tables + provider contract). `graph.core.Runtime` and `localization` compile against
  `UnityEngine` core; `graph.core.Runtime.Core` does not compile against `UnityEngine` at all.
- **Capabilities** — domain-neutral services above the substrate: extra execution engines and standard
  nodes (`graph.standard`), the neutral run-snapshot model + `IGraphSaveStore` port (`graph.save`), and what ties graphs
  to the localization tools (`graph.localization`), so that `localization` itself knows nothing about graphs.
- **Verticals** — one gameplay domain each: dialogue, quests, scene-flow. A vertical composes T0/T1
  but knows nothing about its sibling verticals; cross-domain links happen in the **consumer project**
  (via shared context primitives — signals, variables, collections — never via a compile-time edge).
- **Adapters** — the only assemblies allowed to reference something outside the ecosystem
  (Unity optional packages, UnitySaveSystem, UGUI/TMP/InputSystem). An adapter exists at one of two
  granularities, both established patterns:
  - a **separate package** when the external dependency can't be assumed installed
    (`graphsave.savesystem` → UnitySaveSystem, `graph.gameflow.addressables` → `com.unity.addressables`);
  - a **sub-assembly of the package** when it adapts an optional Unity package
    or module (`localization/Localization.Unity` → `com.unity.localization`,
    `localization/Localization.BuiltIn` → the localization built into Unity 6.7, `graph.dialogue/UI`).

- **Generation tooling** — `graph.import` reads structured external data (spreadsheets, or a small
  dedicated dialogue interchange format) and *authors* real assets for one or more T2 verticals
  (`graph.quest`, `graph.gameflow`, `graph.dialogue`), through those verticals' own public
  builder/authoring APIs — never by hand-assembling their node data. This is deliberately allowed to
  reference more than one vertical at once, which would otherwise violate rule 2. The distinction rule
  2 actually protects — no *graph-execution-time* coupling between verticals — still holds: `graph.import`
  never runs at gameplay time, produces no shared runtime type, and nothing in T0–T3 is allowed to
  reference it back (a one-way, Editor-only edge). A generated flow step referencing generated dialogue
  content still goes through `SubGraphNodeData` (rule matches the sibling constraint below), never a
  direct C# reference between the two verticals' runtime types.

  An adapter package can itself split Runtime/Editor like any T0–T2 package (e.g.
  `graph.gameflow.addressables.Editor` plugs Addressables scene AND graph entries into `graph.gameflow`'s
  `LoadSceneAction`/`UnloadSceneAction`/`GraphKeyRegistryWindow` via opt-in registries the vertical's
  Editor assembly exposes — the vertical's own Editor assembly stays external-dependency-free, per
  rule 3). Since asmdef references are not transitive, `graph.gameflow.addressables.Editor` also
  references `graph.core.Runtime`/`graph.core.Runtime.Core` directly wherever it needs a T0 type
  (e.g. `BaseGraph`) that `graph.gameflow.Editor` merely re-exposes rather than owns.

## The rules

1. **Dependencies point downward only** (T3 → T2 → T1 → T0), enforced by the compiler through asmdef
   references — an illegal `using` is a compile error, not a review convention.
2. **Verticals never reference verticals.** If two domains must cooperate at runtime, they do it
   through the shared context primitives in the consumer's composition, not through a package edge.
   The one sanctioned exception is T4 generation tooling (`graph.import`), which may reference several
   verticals AT ONCE because it never executes a graph — it only authors assets through their public
   builder APIs, one-way, Editor-only (see the Generation tooling tier description above).
3. **External dependencies live only in adapters.** A `Runtime` assembly of T0–T2 references nothing
   but other ecosystem assemblies. Wanting an external ref in a vertical is the signal that a port +
   adapter is missing.
4. **Runtime never references Editor.** Editor assemblies sit beside their Runtime, never under it.
5. **Ports live next to the model, adapters live apart.** The interface (`IGraphSaveStore`,
   `ILocalizationProvider`, `ISceneLoader`, `IDialoguePlaybackSource`) ships in the lib that defines
   the contract; concrete integrations ship in an adapter assembly the consumer opts into.
6. **Libs ship data + seams, never concrete visuals.** In-game UI is consumer territory; the `UI`
   adapter provides optional building blocks, not a mandatory presentation layer.
7. **The save core depends on no backend.** `save.core` references neither `save.json` nor `save.playerprefs` (nor
   any backend added later), so that a game installs only the ones it needs. Backend-specific convenience code
   (e.g. `WithJson()`) lives in that backend's package.

## Enforcement

Two layers:

- **The compiler** — asmdef `references` arrays are the dependency arrows; nothing outside them
  resolves.
- **The dependency-matrix test** —
  [`DependencyMatrixTests`](../packages/samples/com.faolline.graph.sandbox/Tests/EditMode/Architecture/DependencyMatrixTests.cs)
  (in `graph.sandbox`, EditMode) re-reads every ecosystem asmdef and checks it against a declared
  allowlist of edges. It fails when an assembly appears that isn't in the matrix, when a matrix entry
  goes stale, or when any asmdef gains a reference outside its allowed set. Adding an edge is always a
  **conscious, reviewed act**: update the matrix in the test *and this document* in the same commit.

## Adding a new package — checklist

1. Fork `com.faolline.graph.starter` (see its README).
2. Pick the tier first; that decides the allowed `references` of the Runtime asmdef.
3. External dependency needed? Put it behind a port in your Runtime and adapt it in a `*.Something`
   sub-assembly or a sibling `.bridge` package — never in the Runtime itself.
4. Declare the new assemblies in `DependencyMatrixTests.Allowed` and add them to the diagram above.
5. Add the package to `INSTALL.md`'s dependency graph and (if consumer-installable) to the module
   selector whitelist (`com.faolline.foundation.installer/Editor/FaollineModules.json`).

## Relationship to Clean Architecture

The ecosystem is a set of libraries, not an application, so it doesn't reproduce the classic
Domain/Application/Infrastructure/Presentation folders — it implements the same *principles* at
package granularity: compiler-enforced dependency direction (rules 1–4), ports & adapters (rule 5),
and presentation kept out of the core (rule 6). For how a game built on Clean Architecture should
consume these packages, see [`INTEGRATION.md`](INTEGRATION.md). For how a downstream package injects
its own inspector UI into the graph editor without violating rule 2/3, see
[`EXTENSIBILITY.md`](EXTENSIBILITY.md).
