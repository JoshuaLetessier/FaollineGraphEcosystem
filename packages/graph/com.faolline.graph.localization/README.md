# Faolline Graph Localization

What ties graphs to `com.faolline.graphlocalization`, which knows nothing about graphs:

- `ILocalizedGraph` and `GraphLocalizationFlags`: which nodes have a localized text, voice or asset.
- The "Localization" section of the node and graph inspectors.
- `LocalizedLineTable`: the texts and voices of one graph's nodes, for a graph tool's editor.
- Saving a graph rebuilds the tables (when auto build is on).

Dialogue and quest graphs depend on it. Tables, providers and the build itself are in the localization package.
