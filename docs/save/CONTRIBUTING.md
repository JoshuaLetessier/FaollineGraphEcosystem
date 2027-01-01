# Contributing to UnitySaveSystem

Thanks for considering a contribution! This repo is a set of Unity Package Manager (UPM)
packages (`Packages/com.faolline.savesystem.*`), not a full Unity project — see
[`Packages/com.faolline.savesystem.core/README.md`](Packages/com.faolline.savesystem.core/README.md)
and the root [`README.md`](README.md) for the architecture and usage.

## Getting set up

There's no build system or CLI test runner in this repo. To work on it:

1. Clone/checkout the repo somewhere Unity can see it — either directly under a project's
   `Packages/` folder, or nested inside `Assets/` (Unity discovers `.asmdef` files anywhere,
   the special top-level `Packages/` convention only matters for UPM resolution).
2. Open the consuming project in the Unity Editor version declared in each package's
   `package.json` (`"unity"` field) so scripts compile and `.meta` files get generated for any
   new file.

## Running the tests

Each package's `Tests/EditMode/` folder has an EditMode test assembly (NUnit + Unity Test
Framework). Run them either from the Editor's **Test Runner** window (`Window > General > Test
Runner`), or headless via Unity's CLI:

```
Unity.exe -batchmode -nographics -projectPath <path-to-consuming-project> \
  -runTests -testPlatform EditMode \
  -testResults results.xml -logFile run.log
```

Do **not** pass `-quit` alongside `-runTests` — Unity handles the exit itself once tests finish,
and `-quit` makes it exit before the test run starts.

## Code style

- Match the language (French or English) already used in the file you're editing for logs and
  comments — the codebase currently mixes both per-file rather than being uniform; don't
  convert an existing file wholesale as a drive-by change.
- Keep `Packages/<name>.meta` and per-file `.meta` files in sync when adding/removing/renaming
  files. Let the Editor generate them (open the project once) rather than hand-authoring GUIDs.
- `com.faolline.savesystem.core` must stay free of any dependency on the optional modules
  (JSON, PlayerPrefs, future ones) — that separation is what lets users install only the
  backends they need. Put backend-specific convenience code (e.g. `WithJson()`) in that
  backend's own package instead.

## Adding a new storage backend module

1. Create a new package under `Packages/`.
2. Implement `ISaveSystem<T>` (see `com.faolline.savesystem.json` or `.playerprefs` for
   reference).
3. Add a `package.json` depending on `com.faolline.savesystem.core`.
4. Add a `.asmdef` referencing `SaveSystemCore`.
5. Register the module in
   `Packages/com.faolline.savesystem.core/Editor/SaveSystemModules.json` so it shows up in the
   `Window > Save System Modules` picker.
6. Add EditMode tests under `Tests/EditMode/` following the existing packages' structure.

## Submitting changes

- Open a PR against `main` with a clear description of the change and, for behavior changes,
  what you tested (ideally: which EditMode tests cover it, and the batchmode run result).
- Bump the relevant `package.json` version(s) and add an entry to
  [`Packages/com.faolline.savesystem.core/CHANGELOG.md`](Packages/com.faolline.savesystem.core/CHANGELOG.md)
  if the change is user-facing. If you bump `com.faolline.savesystem.core`'s version, update the
  pinned dependency in `com.faolline.savesystem.json/package.json` and
  `com.faolline.savesystem.playerprefs/package.json` too.
- Keep PRs focused — a bug fix doesn't need an unrelated refactor riding along with it.
