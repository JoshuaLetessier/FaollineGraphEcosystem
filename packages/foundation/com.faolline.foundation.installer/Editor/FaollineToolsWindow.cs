using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Faolline.Installer
{
    /// <summary>
    /// Lets a consumer of the Faolline tools pick which tools to install via a checkbox UI.
    /// The installable set (the "whitelist") is declared in <c>FaollineModules.json</c> shipped beside
    /// this script — sample/verification packages are intentionally omitted, so they are never offered.
    /// Selections are applied with the official <see cref="Client.AddAndRemove(string[], string[])"/> API
    /// (UPM rewrites the manifest correctly), and module dependencies are resolved automatically.
    /// A row can also represent an external backend rather than an ecosystem package — a plain Unity
    /// registry package (<c>"registry": true</c>, e.g. the optional Unity Localization backend) or a
    /// package from a different git repo (<c>"gitUrl"</c> override, e.g. the external UnitySaveSystem
    /// backend) — those are prefixed "↳" and pulled in automatically via <c>dependsOn</c> once the
    /// bridge package that needs them is ticked.
    /// Menu: <c>Window ▸ Faolline ▸ Faolline Tools</c>.
    /// </summary>
    public class FaollineToolsWindow : EditorWindow
    {
        [Serializable]
        internal class ModuleEntry
        {
            public string displayName;
            public string package;

            /// <summary>The heading the window lists the module under: one of <see cref="Categories"/>.</summary>
            public string category;

            /// <summary>Domain folder holding the package under <see cref="ModuleConfig.basePath"/>.</summary>
            public string folder;

            public string version;
            public bool required;
            public string[] dependsOn;

            /// <summary>True for a plain registry package (e.g. Unity's own com.unity.* packages) —
            /// added by package name/version instead of a git URL built from <see cref="ModuleConfig.repository"/>.</summary>
            public bool registry;

            /// <summary>Explicit override for modules living in a different git repository than this
            /// ecosystem (e.g. the external UnitySaveSystem backend). Takes precedence over the default
            /// git URL built from <see cref="ModuleConfig.repository"/>/<see cref="ModuleConfig.basePath"/>.</summary>
            public string gitUrl;
        }

        [Serializable]
        private class ModuleConfig
        {
            public string repository;
            public string branch;
            public string basePath;
            public List<ModuleEntry> modules;
        }

        private static readonly string[] Categories = { "Common", "Graph", "Localization", "Accessibility", "Save" };

        private ModuleConfig _config;
        private Vector2 _scroll;
        private readonly Dictionary<string, bool> _installed = new Dictionary<string, bool>();
        private readonly Dictionary<string, string> _installedVersions = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _installedPackageIds = new Dictionary<string, string>();
        private readonly Dictionary<string, bool> _desired = new Dictionary<string, bool>();
        private ListRequest _listRequest;
        private AddAndRemoveRequest _modifyRequest;
        private string _status;
        private int _updatesAvailable;

        [MenuItem("Window/Faolline/Faolline Tools")]
        public static void ShowWindow()
        {
            var win = GetWindow<FaollineToolsWindow>(Tr.T("Faolline Tools"));
            win.minSize = new Vector2(420, 240);
        }

        private void OnEnable()
        {
            titleContent = new GUIContent(Tr.T("Faolline Tools"));
            _status = Tr.T("Loading…");
            LoadConfig();
            RefreshInstalled();
        }

        // ── Config ──────────────────────────────────────────────────────────

        private void LoadConfig()
        {
            string json = null;
            foreach (var guid in AssetDatabase.FindAssets("FaollineModules"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith("FaollineModules.json", StringComparison.Ordinal)) continue;
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (asset != null) { json = asset.text; break; }
            }

            if (string.IsNullOrEmpty(json))
            {
                _status = Tr.T("FaollineModules.json not found.");
                return;
            }

            _config = JsonUtility.FromJson<ModuleConfig>(json);
            _desired.Clear();
            if (_config?.modules != null)
                foreach (var m in _config.modules)
                    _desired[m.package] = m.required;
        }

        private void RefreshInstalled()
        {
            _status = Tr.T("Checking installed packages…");
            _listRequest = Client.List(offlineMode: true, includeIndirectDependencies: false);
        }

        // ── Async pump ──────────────────────────────────────────────────────

        private void Update()
        {
            if (_listRequest != null && _listRequest.IsCompleted)
            {
                if (_listRequest.Status == StatusCode.Success)
                {
                    _installed.Clear();
                    _installedVersions.Clear();
                    _installedPackageIds.Clear();
                    foreach (var p in _listRequest.Result)
                    {
                        _installed[p.name] = true;
                        _installedVersions[p.name] = p.version;
                        _installedPackageIds[p.name] = p.packageId;
                    }

                    _updatesAvailable = 0;
                    if (_config?.modules != null)
                    {
                        foreach (var m in _config.modules)
                        {
                            _desired[m.package] = m.required || _installed.ContainsKey(m.package);
                            if (IsUpdateAvailable(m)) _updatesAvailable++;
                        }
                    }

                    _status = _updatesAvailable > 0
                        ? Tr.F("Ready — {0} update(s) available.", _updatesAvailable)
                        : Tr.T("Ready — all packages up to date.");
                }
                else
                {
                    _status = Tr.T("Failed to list packages: ") + _listRequest.Error?.message;
                }
                _listRequest = null;
                Repaint();
            }

            if (_modifyRequest != null && _modifyRequest.IsCompleted)
            {
                bool ok = _modifyRequest.Status == StatusCode.Success;
                _status = ok ? Tr.T("Applied.") : Tr.T("Apply failed: ") + _modifyRequest.Error?.message;
                _modifyRequest = null;
                if (ok) RefreshInstalled();
                Repaint();
            }
        }

        // ── UI ──────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(Tr.T("Faolline Tools — Modules"), EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                Tr.T("Tick the packages to install. Dependencies are added automatically. Only the packages listed here are offered — samples and verification packages are never pulled in."),
                MessageType.None);

            if (_config != null)
            {
                var gitRef = ResolveRef();
                var pinnedToCore = _installedPackageIds.ContainsKey("com.faolline.graph.core") &&
                                   !string.IsNullOrEmpty(gitRef) && gitRef != _config.branch;
                var refLabel = string.IsNullOrEmpty(gitRef) ? Tr.T("(no ref)") : gitRef;
                GUILayout.Label(
                    pinnedToCore
                        ? Tr.F("New/updated packages will be pinned to '{0}' — matching the installed Graph Core.", refLabel)
                        : Tr.F("New/updated packages will be pulled from '{0}' (this repo's configured default).", refLabel),
                    EditorStyles.wordWrappedMiniLabel);
            }

            bool busy = _listRequest != null || _modifyRequest != null;

            if (_config?.modules == null)
            {
                EditorGUILayout.HelpBox(_status, MessageType.Warning);
                return;
            }

            using (new EditorGUI.DisabledScope(busy))
            {
                _scroll = EditorGUILayout.BeginScrollView(_scroll);
                foreach (var group in ByCategory(_config.modules))
                {
                    EditorGUILayout.Space(10);
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    DrawHeader(group);
                    foreach (var m in group) DrawModule(m);
                    EditorGUILayout.Space(2);
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.Space(8);
            using (new EditorGUI.DisabledScope(busy))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(Tr.T("Apply"), GUILayout.Height(28)))
                    Apply();
                using (new EditorGUI.DisabledScope(_updatesAvailable == 0))
                {
                    if (GUILayout.Button(Tr.F("Update All ({0})", _updatesAvailable), GUILayout.Height(28), GUILayout.MinWidth(140), GUILayout.ExpandWidth(false)))
                        UpdateAll();
                }
                if (GUILayout.Button(Tr.T("Force Update All"), GUILayout.Height(28), GUILayout.MinWidth(140), GUILayout.ExpandWidth(false)))
                        ForceUpdateAll();
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(_status, EditorStyles.miniLabel);
        }

        // A coloured band with the category's name and how many of its packages are installed.
        private void DrawHeader(IGrouping<string, ModuleEntry> group)
        {
            var band = EditorGUILayout.GetControlRect(false, 22);
            EditorGUI.DrawRect(band, EditorGUIUtility.isProSkin ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.62f, 0.76f, 0.9f));

            var name = new Rect(band.x + 6, band.y, band.width - 66, band.height);
            var count = new Rect(band.xMax - 60, band.y, 54, band.height);
            var right = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight };
            GUI.Label(name, CategoryLabel(group.Key), new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleLeft });
            GUI.Label(count, $"{group.Count(m => _installed.ContainsKey(m.package))} / {group.Count()}", right);
        }

        // One row: the name takes the width left by the version and the state; the package id is its tooltip.
        private void DrawModule(ModuleEntry m)
        {
            EditorGUILayout.BeginHorizontal();

            bool current = _desired.TryGetValue(m.package, out var d) && d;
            using (new EditorGUI.DisabledScope(m.required))
            {
                bool next = EditorGUILayout.ToggleLeft(new GUIContent(m.displayName, m.package), current,
                    GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));
                if (next != current) _desired[m.package] = next;
            }

            var version = string.Empty;
            bool isInstalled = _installed.ContainsKey(m.package);
            bool outdated = isInstalled && IsUpdateAvailable(m);
            if (isInstalled && _installedVersions.TryGetValue(m.package, out var installedVersion))
                version = outdated ? $"{installedVersion} → {m.version}" : installedVersion;

            var color = GUI.color;
            if (outdated) GUI.color = new Color(1f, 0.75f, 0.2f);
            GUILayout.Label(version, EditorStyles.miniLabel, GUILayout.Width(90));
            GUI.color = color;

            var state = m.required ? Tr.T("required") : isInstalled ? Tr.T("installed") : string.Empty;
            GUILayout.Label(state, EditorStyles.miniLabel, GUILayout.Width(56));

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>The modules under their categories, in <see cref="Categories"/> order, unknown ones last.</summary>
        internal static List<IGrouping<string, ModuleEntry>> ByCategory(IEnumerable<ModuleEntry> modules)
            => modules.GroupBy(m => m.category)
                .OrderBy(g => Array.IndexOf(Categories, g.Key) is var i && i < 0 ? Categories.Length : i)
                .ToList();

        private static string CategoryLabel(string category)
        {
            switch (category)
            {
                case "Common": return Tr.T("Common");
                case "Graph": return Tr.T("Graph");
                case "Localization": return Tr.T("Localization");
                case "Accessibility": return Tr.T("Accessibility");
                case "Save": return Tr.T("Save");
                default: return category;
            }
        }

        // ── Version check ───────────────────────────────────────────────────

        private bool IsUpdateAvailable(ModuleEntry m)
        {
            if (string.IsNullOrEmpty(m.version)) return false;
            if (!_installedVersions.TryGetValue(m.package, out var installed)) return false;
            return CompareVersions(installed, m.version) < 0;
        }

        private static int CompareVersions(string a, string b)
        {
            var pa = ParseVersion(a);
            var pb = ParseVersion(b);
            for (int i = 0; i < 3; i++)
            {
                if (pa[i] < pb[i]) return -1;
                if (pa[i] > pb[i]) return 1;
            }
            return 0;
        }

        private static int[] ParseVersion(string v)
        {
            var result = new int[3];
            if (string.IsNullOrEmpty(v)) return result;
            var parts = v.Split('.');
            for (int i = 0; i < Mathf.Min(parts.Length, 3); i++)
                int.TryParse(parts[i], out result[i]);
            return result;
        }

        // ── Update all ─────────────────────────────────────────────────────

        private void UpdateAll()
        {
            if (_config?.modules == null) return;
            var toAdd = new List<string>();
            foreach (var m in _config.modules)
                if (IsUpdateAvailable(m))
                    toAdd.Add(BuildIdentifier(m));

            if (toAdd.Count == 0) { _status = Tr.T("Nothing to update."); return; }
            _status = Tr.F("Updating {0} package(s)…", toAdd.Count);
            _modifyRequest = Client.AddAndRemove(toAdd.ToArray(), new string[0]);
        }

        /// <summary>Fetches every installed module again, whatever its version. Adds nothing else than the dependencies
        /// an update may have gained.</summary>
        private void ForceUpdateAll()
        {
            if (_config?.modules == null) return;
            var modules = WithDependencies(_config.modules, _installed.Keys);
            var toAdd = _config.modules.Where(m => modules.Contains(m.package)).Select(BuildIdentifier).ToList();

            _status = Tr.F("Force-updating {0} package(s)…", toAdd.Count);
            _modifyRequest = Client.AddAndRemove(toAdd.ToArray(), new string[0]);
        }

        // ── Apply ───────────────────────────────────────────────────────────

        private void Apply()
        {
            var final = WithDependencies(_config.modules, _config.modules
                .Where(m => m.required || (_desired.TryGetValue(m.package, out var on) && on))
                .Select(m => m.package));

            var toAdd = new List<string>();
            var toRemove = new List<string>();
            foreach (var m in _config.modules)
            {
                bool want = final.Contains(m.package);
                bool have = _installed.ContainsKey(m.package);
                if (want && !have) toAdd.Add(BuildIdentifier(m));
                else if (!want && have && !m.required) toRemove.Add(m.package);
            }

            if (toAdd.Count == 0 && toRemove.Count == 0)
            {
                _status = Tr.T("Nothing to change.");
                return;
            }

            _status = Tr.F("Applying  (+{0} / -{1})…", toAdd.Count, toRemove.Count);
            _modifyRequest = Client.AddAndRemove(toAdd.ToArray(), toRemove.ToArray());
        }

        /// <summary>The given packages that are modules, and every module they depend on.</summary>
        internal static HashSet<string> WithDependencies(IEnumerable<ModuleEntry> modules, IEnumerable<string> packages)
        {
            var byPackage = modules.ToDictionary(m => m.package);
            var result = new HashSet<string>();
            void Add(string package)
            {
                if (!byPackage.TryGetValue(package, out var module) || !result.Add(package) || module.dependsOn == null) return;
                foreach (var dependency in module.dependsOn) Add(dependency);
            }
            foreach (var package in packages) Add(package);
            return result;
        }

        /// <summary>UPM identifier for a module: a bare package name for <see cref="ModuleEntry.registry"/>
        /// packages (resolved via the registry, e.g. com.unity.*), an explicit <see cref="ModuleEntry.gitUrl"/>
        /// override for packages living in a different repo (e.g. UnitySaveSystem), or otherwise the default
        /// git URL built from this ecosystem's repo + basePath (+ <see cref="ResolveRef"/>).</summary>
        private string BuildIdentifier(ModuleEntry m)
        {
            if (m.registry) return m.package;
            if (!string.IsNullOrEmpty(m.gitUrl)) return m.gitUrl;
            var url = $"{_config.repository}?path={_config.basePath}/{m.folder}/{m.package}";
            var gitRef = ResolveRef();
            if (!string.IsNullOrEmpty(gitRef)) url += $"#{gitRef}";
            return url;
        }

        /// <summary>
        /// The git ref every module this window installs should be pinned to. Mirrors whatever
        /// <c>com.faolline.graph.core</c> is <em>actually</em> resolved at (read back from its own
        /// <see cref="UnityEditor.PackageManager.PackageInfo.packageId"/>, which carries the resolved
        /// <c>#ref</c> — a tag, branch, or commit — for a git-sourced package) rather than the fixed
        /// <see cref="ModuleConfig.branch"/> from the config. A project pinned to a tag (see
        /// <c>INSTALL.md</c>'s tagged-link guidance) would otherwise still pull every OTHER module from
        /// <c>#master</c>, defeating the pin. Falls back to <see cref="ModuleConfig.branch"/> only when
        /// graphcore isn't installed yet (first bootstrap) or wasn't installed from git at all (no <c>#</c>
        /// in its <c>packageId</c> — e.g. a local/embedded/tarball install).
        /// </summary>
        private string ResolveRef()
        {
            if (_installedPackageIds.TryGetValue("com.faolline.graph.core", out var packageId) &&
                !string.IsNullOrEmpty(packageId))
            {
                var hashIndex = packageId.LastIndexOf('#');
                if (hashIndex >= 0 && hashIndex < packageId.Length - 1)
                    return packageId.Substring(hashIndex + 1);
            }
            return _config?.branch;
        }
    }
}
