using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Faolline.Graph.Sandbox.Tests
{
    /// <summary>
    /// Locks the ecosystem's assembly dependency matrix (see <c>ARCHITECTURE.md</c> at the repo root).
    /// The asmdef references already make an illegal <c>using</c> a compile error; this test makes adding
    /// an illegal asmdef <em>reference</em> a test failure, so the tier rules (verticals never reference
    /// each other, external dependencies live only in adapter assemblies, Runtime never references Editor)
    /// survive future edits. Adding a new assembly or a new edge is fine — declare it here on purpose and
    /// update <c>ARCHITECTURE.md</c> in the same commit.
    /// </summary>
    [TestFixture]
    public class DependencyMatrixTests
    {
        // ── Ecosystem assembly names ────────────────────────────────────────────
        private const string CoreRuntime         = "com.faolline.graph.core.Runtime";
        private const string CoreRuntimeCore     = "com.faolline.graph.core.Runtime.Core";
        private const string CoreEditor          = "com.faolline.graph.core.Editor";
        private const string CoreTests           = "com.faolline.graph.core.Tests.EditMode";
        private const string LocRuntime          = "com.faolline.localization.Runtime";
        private const string LocEditor           = "com.faolline.localization.Editor";
        private const string LocUnity            = "com.faolline.localization.Localization.Unity";
        private const string LocUnityEditor      = "com.faolline.localization.Localization.Unity.Editor";
        private const string LocBuiltIn          = "com.faolline.localization.Localization.BuiltIn";
        private const string LocBuiltInEditor    = "com.faolline.localization.Localization.BuiltIn.Editor";
        private const string LocTests            = "com.faolline.localization.Tests.EditMode";
        private const string LocBuiltInTests     = "com.faolline.localization.Localization.BuiltIn.Tests.EditMode";
        private const string LocUnityTests       = "com.faolline.localization.Localization.Unity.Tests.EditMode";
        private const string GraphLocRuntime     = "com.faolline.graph.localization.Runtime";
        private const string GraphLocEditor      = "com.faolline.graph.localization.Editor";
        private const string GraphLocTests       = "com.faolline.graph.localization.Tests.EditMode";
        private const string GraphLocBuiltInTests = "com.faolline.graph.localization.Localization.BuiltIn.Tests.EditMode";
        private const string GraphLocUnityTests  = "com.faolline.graph.localization.Localization.Unity.Tests.EditMode";
        private const string InstallerEditor     = "com.faolline.foundation.installer.Editor";
        private const string InstallerTests      = "com.faolline.foundation.installer.Tests.Editor";
        private const string EditorTools         = "com.faolline.foundation.editor";
        private const string StdRuntime          = "com.faolline.graph.standard.Runtime";
        private const string StdEditor           = "com.faolline.graph.standard.Editor";
        private const string StdTests            = "com.faolline.graph.standard.Tests.EditMode";
        private const string SaveRuntime         = "com.faolline.graph.save.Runtime";
        private const string SaveTests           = "com.faolline.graph.save.Tests.EditMode";
        private const string SaveBridgeRuntime   = "com.faolline.graphsave.savesystem.Runtime";
        private const string SaveBridgeTests     = "com.faolline.graphsave.savesystem.Tests.EditMode";
        private const string AddrBridgeRuntime   = "com.faolline.graph.gameflow.addressables.Runtime";
        private const string AddrBridgeEditor    = "com.faolline.graph.gameflow.addressables.Editor";
        private const string AddrBridgeTests     = "com.faolline.graph.gameflow.addressables.Tests.EditMode";
        private const string AddrBridgeTestsPlay = "com.faolline.graph.gameflow.addressables.Tests.PlayMode";
        private const string DialogueRuntime     = "com.faolline.graph.dialogue.Runtime";
        private const string DialogueEditor      = "com.faolline.graph.dialogue.Editor";
        private const string DialogueUI          = "com.faolline.graph.dialogue.UI";
        private const string DialogueTests       = "com.faolline.graph.dialogue.Tests.EditMode";
        private const string DialogueTestsPlay   = "com.faolline.graph.dialogue.Tests.PlayMode";
        private const string DialogueUITests     = "com.faolline.graph.dialogue.UI.Tests.EditMode";
        private const string DialogueUITestsPlay = "com.faolline.graph.dialogue.UI.Tests.PlayMode";
        private const string QuestRuntime        = "com.faolline.graph.quest.Runtime";
        private const string QuestEditor         = "com.faolline.graph.quest.Editor";
        private const string QuestTests          = "com.faolline.graph.quest.Tests.EditMode";
        private const string FlowRuntime         = "com.faolline.graph.gameflow.Runtime";
        private const string FlowEditor          = "com.faolline.graph.gameflow.Editor";
        private const string FlowTests           = "com.faolline.graph.gameflow.Tests.EditMode";
        private const string FlowTestsPlay       = "com.faolline.graph.gameflow.Tests.PlayMode";
        private const string ImportRuntime       = "com.faolline.graph.import.Runtime";
        private const string ImportEditor        = "com.faolline.graph.import.Editor";
        private const string ImportTests         = "com.faolline.graph.import.Tests.EditMode";
        private const string GraphTestRuntime    = "com.faolline.graph.sandbox.Runtime";
        private const string GraphTestEditor     = "com.faolline.graph.sandbox.Editor";
        private const string GraphTestTests      = "com.faolline.graph.sandbox.Tests.EditMode";
        private const string StarterRuntime      = "com.faolline.graph.starter.Runtime";
        private const string StarterEditor       = "com.faolline.graph.starter.Editor";
        private const string StarterTests        = "com.faolline.graph.starter.Tests.EditMode";

        private const string A11yRuntime         = "com.faolline.accessibility.Runtime";
        private const string A11yUGui            = "com.faolline.accessibility.UGUI";
        private const string A11yTests           = "com.faolline.accessibility.Tests.EditMode";
        private const string A11yUGuiTests       = "com.faolline.accessibility.Tests.UGUI";
        private const string A11yTestsPlay       = "com.faolline.accessibility.Tests.PlayMode";
        private const string A11yInput           = "com.faolline.accessibility.InputSystem";
        private const string A11yInputTests      = "com.faolline.accessibility.Tests.InputSystem";
        private const string A11yInputTestsPlay  = "com.faolline.accessibility.Tests.InputSystemPlayMode";

        private const string A11yEditor          = "com.faolline.accessibility.Editor";
        private const string A11yEditorUGui      = "com.faolline.accessibility.Editor.UGUI";
        private const string A11yEditorInput     = "com.faolline.accessibility.Editor.InputSystem";
        private const string A11yEditorTests     = "com.faolline.accessibility.Tests.Editor";
        private const string LocA11yEditor       = "com.faolline.localization.Editor.Accessibility";

        // ── External assembly names (Unity + UnitySaveSystem) ───────────────────
        private const string TestRunner        = "UnityEngine.TestRunner";
        private const string TestRunnerEditor  = "UnityEditor.TestRunner";
        private const string UnityLoc          = "Unity.Localization";
        private const string UnityLocEditor    = "Unity.Localization.Editor";
        private const string UnityResourceMgr  = "Unity.ResourceManager";
        private const string TextMeshPro       = "Unity.TextMeshPro";
        private const string UGui              = "UnityEngine.UI";
        private const string InputSystem       = "Unity.InputSystem";
        private const string SaveSystemCore    = "com.faolline.save.core.Runtime";
        private const string SaveSystemJson    = "com.faolline.save.json.Runtime";
        private const string UnityAddr         = "Unity.Addressables";
        private const string UnityAddrEditor   = "Unity.Addressables.Editor";

        /// <summary>
        /// The allowed reference set per assembly (the architecture, as data). A reference absent from an
        /// assembly's set fails <see cref="NoAssemblyReferencesOutsideItsAllowedSet"/>. Sets are upper
        /// bounds — removing a reference from an asmdef never fails this test.
        /// </summary>
        private static readonly Dictionary<string, string[]> Allowed = new Dictionary<string, string[]>
        {
            // ── Tier 0 · Foundation (no references at all) ───────────────────────────
            [CoreRuntime] = new[] { CoreRuntimeCore },
            [CoreRuntimeCore] = new string[0],
            [LocRuntime]  = new string[0],
            // Usable outside the ecosystem: it references nothing of it.
            [A11yRuntime] = new string[0],
            [A11yUGui]    = new[] { A11yRuntime, TextMeshPro, UGui },
            [A11yInput]   = new[] { A11yRuntime, InputSystem },
            [A11yEditor]      = new[] { A11yRuntime },
            [A11yEditorUGui]  = new[] { A11yRuntime, A11yEditor, A11yUGui, TextMeshPro, UGui },
            [A11yEditorInput] = new[] { A11yEditor, InputSystem },
            // Compiled only when accessibility is there: localization does not depend on it.
            [LocA11yEditor]   = new[] { LocEditor, A11yEditor },

            // ── Tier 1 · Neutral capabilities (foundation only) ─────────────────
            [StdRuntime]  = new[] { CoreRuntime, CoreRuntimeCore },
            [SaveRuntime] = new[] { CoreRuntime, CoreRuntimeCore },

            [GraphLocRuntime] = new[] { LocRuntime },

            // ── Tier 2 · Verticals (tiers 0–1 only, never another vertical) ─────
            [DialogueRuntime] = new[] { CoreRuntime, CoreRuntimeCore, LocRuntime, GraphLocRuntime },
            [QuestRuntime]    = new[] { CoreRuntime, CoreRuntimeCore, StdRuntime, LocRuntime, GraphLocRuntime },
            [FlowRuntime]     = new[] { CoreRuntime, CoreRuntimeCore, SaveRuntime },

            // ── Tier 3 · Adapters (the only runtime assemblies with external refs) ──
            [LocUnity]          = new[] { LocRuntime, UnityLoc, UnityResourceMgr },
            [LocBuiltIn]        = new[] { LocRuntime }, // Unity 6.7's own module: no asmdef reference to declare
            [DialogueUI]        = new[] { CoreRuntime, CoreRuntimeCore, DialogueRuntime, LocRuntime, GraphLocRuntime, TextMeshPro, UGui, InputSystem, A11yRuntime, A11yUGui },
            [SaveBridgeRuntime] = new[] { SaveRuntime, SaveSystemCore },
            [AddrBridgeRuntime] = new[] { FlowRuntime, CoreRuntime, CoreRuntimeCore, UnityAddr, UnityResourceMgr },

            // ── Editor assemblies (own package + upstream Runtime/Editor pairs) ─
            [CoreEditor]     = new[] { EditorTools, CoreRuntime, CoreRuntimeCore },
            [LocEditor]      = new[] { EditorTools, LocRuntime },
            [GraphLocEditor] = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, CoreEditor, LocRuntime, LocEditor, GraphLocRuntime },
            [LocUnityEditor] = new[] { LocRuntime, LocEditor, LocUnity, UnityLoc, UnityLocEditor },
            [LocBuiltInEditor] = new[] { LocRuntime, LocEditor, LocBuiltIn },
            [EditorTools]    = new string[0],
            [InstallerEditor] = new string[0], // installs alone, by git URL
            [InstallerTests]  = new[] { InstallerEditor, TestRunner, TestRunnerEditor },
            [StdEditor]      = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, StdRuntime },
            [DialogueEditor] = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, CoreEditor, DialogueRuntime, LocRuntime, GraphLocRuntime, LocEditor, GraphLocEditor, A11yRuntime, A11yEditor, DialogueUI },
            [QuestEditor]    = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, CoreEditor, QuestRuntime, StdRuntime, LocRuntime, GraphLocRuntime, LocEditor, GraphLocEditor },
            [FlowEditor]     = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, CoreEditor, FlowRuntime },
            [AddrBridgeEditor] = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, FlowEditor, UnityAddrEditor },

            // ── Tier 4 · Generation tooling (Editor-only; may reference several verticals AT ONCE
            //    because it never executes a graph — only authors assets via their public builder
            //    APIs; one-way — nothing in T0–T3 may reference it back) ──────────
            [ImportRuntime] = new string[0],
            [ImportEditor]  = new[]
            {
                EditorTools, ImportRuntime, CoreRuntime, CoreRuntimeCore, CoreEditor,
                StdRuntime, StdEditor,
                QuestRuntime, QuestEditor,
                FlowRuntime, FlowEditor,
                DialogueRuntime,
            },

            // ── Dev tooling (internal-only packages; graphTest builds on the starterGraph template
            //    so its suite exercises the template's graph, window, view and inspector) ──────
            [GraphTestRuntime] = new[] { CoreRuntime, CoreRuntimeCore, StdRuntime },
            [GraphTestEditor]  = new[] { EditorTools, GraphTestRuntime, StarterRuntime, CoreRuntime, CoreRuntimeCore, CoreEditor },
            [StarterRuntime]   = new[] { CoreRuntime, CoreRuntimeCore },
            [StarterEditor]    = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, CoreEditor, StarterRuntime },

            // ── Test assemblies ─────────────────────────────────────────────────
            [A11yEditorTests]     = new[] { A11yRuntime, A11yEditor, A11yUGui, A11yEditorUGui, A11yEditorInput, InputSystem, TextMeshPro, UGui, TestRunner, TestRunnerEditor },
            [A11yTests]           = new[] { A11yRuntime, TestRunner, TestRunnerEditor },
            [A11yUGuiTests]       = new[] { A11yRuntime, A11yUGui, TextMeshPro, UGui, TestRunner, TestRunnerEditor },
            [A11yTestsPlay]       = new[] { A11yRuntime, TestRunner },
            [A11yInputTests]      = new[] { A11yRuntime, A11yInput, InputSystem, TestRunner, TestRunnerEditor },
            [A11yInputTestsPlay]  = new[] { A11yRuntime, A11yInput, InputSystem, TestRunner, TestRunnerEditor },
            [CoreTests]           = new[] { EditorTools, CoreRuntime, CoreRuntimeCore, CoreEditor, TestRunner, TestRunnerEditor },
            [LocTests]            = new[] { LocRuntime, LocEditor, TestRunner, TestRunnerEditor },
            [GraphLocTests]       = new[] { GraphLocRuntime, GraphLocEditor, LocRuntime, LocEditor, LocTests, CoreRuntime, CoreRuntimeCore, TestRunner, TestRunnerEditor },
            [GraphLocBuiltInTests] = new[] { GraphLocRuntime, GraphLocEditor, GraphLocTests, LocRuntime, LocEditor, LocBuiltIn, LocBuiltInEditor, LocTests, CoreRuntime, CoreRuntimeCore, TestRunner, TestRunnerEditor },
            [GraphLocUnityTests]  = new[] { GraphLocRuntime, GraphLocEditor, GraphLocTests, LocRuntime, LocEditor, LocUnity, LocUnityEditor, LocTests, CoreRuntime, CoreRuntimeCore, UnityLoc, UnityLocEditor, TestRunner, TestRunnerEditor },
            [LocBuiltInTests]     = new[] { LocRuntime, LocEditor, LocBuiltIn, LocBuiltInEditor, LocTests, TestRunner, TestRunnerEditor },
            [LocUnityTests]       = new[] { LocRuntime, LocEditor, LocUnity, LocTests, LocUnityEditor, UnityLoc, UnityLocEditor, UnityResourceMgr, TestRunner, TestRunnerEditor },
            [StdTests]            = new[] { StdRuntime, StdEditor, CoreRuntime, CoreRuntimeCore, TestRunner, TestRunnerEditor },
            [SaveTests]           = new[] { SaveRuntime, CoreRuntime, CoreRuntimeCore, TestRunner, TestRunnerEditor },
            [SaveBridgeTests]     = new[] { SaveBridgeRuntime, SaveRuntime, CoreRuntime, CoreRuntimeCore, SaveSystemCore, SaveSystemJson, TestRunner, TestRunnerEditor },
            [AddrBridgeTests]     = new[] { AddrBridgeRuntime, AddrBridgeEditor, FlowRuntime, FlowEditor, CoreRuntime, CoreRuntimeCore, UnityAddr, UnityAddrEditor, UnityResourceMgr, TestRunner, TestRunnerEditor },
            [AddrBridgeTestsPlay] = new[] { AddrBridgeRuntime, FlowRuntime, CoreRuntime, CoreRuntimeCore, UnityAddr, UnityAddrEditor, UnityResourceMgr, TestRunner },
            [DialogueTests]       = new[] { EditorTools, DialogueRuntime, DialogueEditor, DialogueUI, CoreRuntime, CoreRuntimeCore, CoreEditor, LocRuntime, GraphLocRuntime, LocEditor, GraphLocEditor, A11yRuntime, A11yEditor, TextMeshPro, UGui, TestRunner, TestRunnerEditor },
            [DialogueTestsPlay]   = new[] { DialogueRuntime, CoreRuntime, CoreRuntimeCore, LocRuntime, GraphLocRuntime, TestRunner, TestRunnerEditor },
            [DialogueUITests]     = new[] { A11yRuntime, A11yUGui, A11yEditor, DialogueEditor, InputSystem, DialogueUI, DialogueRuntime, CoreRuntime, CoreRuntimeCore, LocRuntime, GraphLocRuntime, TextMeshPro, UGui, TestRunner, TestRunnerEditor },
            [DialogueUITestsPlay] = new[] { A11yRuntime, A11yUGui, A11yInput, InputSystem, DialogueUI, DialogueRuntime, CoreRuntime, CoreRuntimeCore, LocRuntime, GraphLocRuntime, TextMeshPro, UGui, TestRunner, TestRunnerEditor },
            [QuestTests]          = new[] { QuestRuntime, QuestEditor, CoreRuntime, CoreRuntimeCore, CoreEditor, StdRuntime, LocRuntime, GraphLocRuntime, LocEditor, GraphLocEditor, SaveRuntime, TestRunner, TestRunnerEditor },
            [FlowTests]           = new[] { FlowRuntime, FlowEditor, CoreRuntime, CoreRuntimeCore, CoreEditor, SaveRuntime, TestRunner, TestRunnerEditor },
            [FlowTestsPlay]       = new[] { FlowRuntime, CoreRuntime, CoreRuntimeCore, TestRunner },
            [ImportTests]         = new[]
            {
                ImportRuntime, ImportEditor, CoreRuntime, CoreRuntimeCore, CoreEditor,
                StdRuntime, StdEditor, QuestRuntime, QuestEditor, FlowRuntime, FlowEditor, DialogueRuntime,
                TestRunner, TestRunnerEditor,
            },
            [GraphTestTests]      = new[] { EditorTools, A11yEditor, GraphTestRuntime, GraphTestEditor, StarterRuntime, StarterEditor, CoreRuntime, CoreRuntimeCore, CoreEditor, TestRunner, TestRunnerEditor },
            [StarterTests]        = new[] { EditorTools, StarterRuntime, StarterEditor, CoreRuntime, CoreRuntimeCore, CoreEditor, TestRunner, TestRunnerEditor },
        };

        // ── Discovery ───────────────────────────────────────────────────────────

        [Serializable]
        private class AsmdefDto
        {
            public string   name;
            public string[] references;
        }

        /// <summary>
        /// All ecosystem asmdefs found in the project, as name → resolved reference names. Ecosystem =
        /// the com.faolline.graph* / com.faolline.graph.starter / com.faolline.accessibility packages; the external
        /// com.faolline.save.* packages (UnitySaveSystem) are deliberately out of scope.
        /// </summary>
        private static Dictionary<string, string[]> FindEcosystemAssemblies()
        {
            var found = new Dictionary<string, string[]>();
            foreach (var path in AssetDatabase.GetAllAssetPaths())
            {
                if (!path.EndsWith(".asmdef", StringComparison.Ordinal)) continue;
                if (!path.Contains("com.faolline.graph") && !path.Contains("com.faolline.graph.starter")
                    && !path.Contains("com.faolline.accessibility") && !path.Contains("com.faolline.foundation") && !path.Contains("com.faolline.localization")) continue;

                var dto = ParseAsmdef(path);
                found[dto.name] = (dto.references ?? new string[0]).Select(ResolveReferenceName).ToArray();
            }
            return found;
        }

        private static AsmdefDto ParseAsmdef(string assetPath)
        {
            var asset = AssetDatabase.LoadAssetAtPath<AssemblyDefinitionAsset>(assetPath);
            Assert.IsNotNull(asset, $"Could not load asmdef at '{assetPath}'.");
            return JsonUtility.FromJson<AsmdefDto>(asset.text);
        }

        /// <summary>Resolves a "GUID:…" asmdef reference to its assembly name; passes names through.</summary>
        private static string ResolveReferenceName(string reference)
        {
            if (!reference.StartsWith("GUID:", StringComparison.Ordinal)) return reference;

            var path = AssetDatabase.GUIDToAssetPath(reference.Substring("GUID:".Length));
            // An unresolvable GUID stays as-is and surfaces as a disallowed reference below.
            return string.IsNullOrEmpty(path) ? reference : ParseAsmdef(path).name;
        }

        // ── Tests ───────────────────────────────────────────────────────────────

        [Test]
        public void EveryEcosystemAssemblyIsDeclaredInTheMatrix()
        {
            var undeclared = FindEcosystemAssemblies().Keys.Where(n => !Allowed.ContainsKey(n)).ToList();

            Assert.IsEmpty(undeclared,
                "New ecosystem assemblies must be placed in the dependency matrix on purpose. " +
                "Add them to DependencyMatrixTests.Allowed (respecting the tier rules) and to ARCHITECTURE.md:\n - " +
                string.Join("\n - ", undeclared));
        }

        [Test]
        public void EveryDeclaredAssemblyExistsOnDisk()
        {
            var found   = FindEcosystemAssemblies();
            var missing = Allowed.Keys.Where(n => !found.ContainsKey(n)).ToList();

            Assert.IsEmpty(missing,
                "Stale matrix entries (renamed or deleted assemblies?). " +
                "Update DependencyMatrixTests.Allowed and ARCHITECTURE.md:\n - " +
                string.Join("\n - ", missing));
        }

        [Test]
        public void NoAssemblyReferencesOutsideItsAllowedSet()
        {
            var violations = new List<string>();
            foreach (var pair in FindEcosystemAssemblies())
            {
                if (!Allowed.TryGetValue(pair.Key, out var allowed)) continue; // reported by the test above

                foreach (var reference in pair.Value.Where(r => !allowed.Contains(r)))
                    violations.Add($"{pair.Key} → {reference}");
            }

            Assert.IsEmpty(violations,
                "Assembly references outside the declared dependency matrix. If the edge is intended, " +
                "add it to DependencyMatrixTests.Allowed AND ARCHITECTURE.md in the same commit — " +
                "mind the tier rules (verticals never reference verticals; external deps only in adapters):\n - " +
                string.Join("\n - ", violations));
        }
    }
}
