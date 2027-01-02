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
    /// The installable set is declared in <c>FaollineModules.json</c> shipped beside this script (samples are not
    /// offered). A ticked tool is added with everything it depends on, from the repository and the ref the installer
    /// itself comes from. A row can also be a plain Unity registry package (<c>"registry": true</c>).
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
            public string[] dependsOn;

            /// <summary>True for a plain registry package (e.g. Unity's own com.unity.* packages), added by name and
            /// version instead of a git URL.</summary>
            public bool registry;
        }

        [Serializable]
        private class ModuleConfig
        {
            public string basePath;
            public List<ModuleEntry> modules;
        }

        private static readonly string[] Categories = { "Common", "Graph", "Localization", "Accessibility", "Save" };

        private ModuleConfig _config;
        private Vector2 _scroll;
        private readonly Dictionary<string, bool> _installed = new Dictionary<string, bool>();
        private readonly Dictionary<string, string> _installedVersions = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _installedRefs = new Dictionary<string, string>();
        private InstallSource _source;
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
            _source = OwnSource();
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
                    _desired[m.package] = false;
        }

        // Null when the installer was not added by git URL (local or embedded copy): there is then nothing to add from.
        private static InstallSource OwnSource()
        {
            var own = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(FaollineToolsWindow).Assembly);
            return own != null && own.source == PackageSource.Git
                ? InstallSource.FromPackageId(own.packageId, own.git.hash)
                : null;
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
                    _installedRefs.Clear();
                    foreach (var p in _listRequest.Result)
                    {
                        _installed[p.name] = true;
                        _installedVersions[p.name] = p.version;
                        _installedRefs[p.name] = p.source == PackageSource.Git
                            ? InstallSource.FromPackageId(p.packageId, p.git.hash).Ref
                            : null;
                    }

                    _updatesAvailable = 0;
                    if (_config?.modules != null)
                    {
                        foreach (var m in _config.modules)
                        {
                            _desired[m.package] = _installed.ContainsKey(m.package);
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

            if (_source != null)
                GUILayout.Label(Tr.F("Packages are added from '{0}', like this installer.", _source.Ref), EditorStyles.wordWrappedMiniLabel);
            else
                EditorGUILayout.HelpBox(Tr.T("This installer was not added by git URL: it cannot add or update packages here."), MessageType.Info);

            bool busy = _listRequest != null || _modifyRequest != null;

            if (_config?.modules == null)
            {
                EditorGUILayout.HelpBox(_status, MessageType.Warning);
                return;
            }

            using (new EditorGUI.DisabledScope(busy))
            {
                _scroll = EditorGUILayout.BeginScrollView(_scroll);
                var needed = Needed();
                foreach (var group in ByCategory(_config.modules))
                {
                    EditorGUILayout.Space(10);
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    DrawHeader(group);
                    foreach (var m in group) DrawModule(m, needed.Contains(m.package));
                    EditorGUILayout.Space(2);
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.Space(8);
            using (new EditorGUI.DisabledScope(busy || _source == null))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(Tr.T("Apply"), GUILayout.Height(28)))
                    Apply();
                using (new EditorGUI.DisabledScope(_updatesAvailable == 0))
                {
                    if (GUILayout.Button(Tr.F("Update All ({0})", _updatesAvailable), GUILayout.Height(28), GUILayout.MinWidth(140), GUILayout.ExpandWidth(false)))
                        UpdateAll();
                }
                if (GUILayout.Button(Tr.T("Align All"), GUILayout.Height(28), GUILayout.MinWidth(140), GUILayout.ExpandWidth(false)))
                        AlignAll();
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

        // The modules a ticked one depends on: ticked and locked in the list.
        private HashSet<string> Needed()
            => WithDependencies(_config.modules, Ticked()
                .SelectMany(p => _config.modules.First(m => m.package == p).dependsOn ?? new string[0]));

        private IEnumerable<string> Ticked()
            => _config.modules.Where(m => _desired.TryGetValue(m.package, out var on) && on).Select(m => m.package);

        // One row: the name takes the width left by the version and the state; the package id is its tooltip.
        private void DrawModule(ModuleEntry m, bool needed)
        {
            EditorGUILayout.BeginHorizontal();

            bool current = _desired.TryGetValue(m.package, out var d) && d;
            using (new EditorGUI.DisabledScope(needed))
            {
                bool next = EditorGUILayout.ToggleLeft(new GUIContent(m.displayName, m.package), current || needed,
                    GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));
                if (!needed && next != current) _desired[m.package] = next;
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

            // A package the user put on another ref is named, and left there until "Align All".
            var other = isInstalled && _installedRefs.TryGetValue(m.package, out var gitRef) ? _source?.OtherRef(gitRef) : null;
            var state = other != null
                ? new GUIContent(other, Tr.F("Installed at '{0}', the installer is at '{1}'.", other, _source.Ref))
                : new GUIContent(needed ? Tr.T("required") : isInstalled ? Tr.T("installed") : string.Empty);
            if (other != null) GUI.color = new Color(1f, 0.75f, 0.2f);
            GUILayout.Label(state, EditorStyles.miniLabel, GUILayout.Width(70));
            GUI.color = color;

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
            var toAdd = _config.modules.Where(IsUpdateAvailable).Select(Identifier).ToList();

            if (toAdd.Count == 0) { _status = Tr.T("Nothing to update."); return; }
            _status = Tr.F("Updating {0} package(s)…", toAdd.Count);
            _modifyRequest = Client.AddAndRemove(toAdd.ToArray(), new string[0]);
        }

        /// <summary>Brings every installed module to the installer's ref, fetching it again. Adds nothing else than the
        /// dependencies it may have gained.</summary>
        private void AlignAll()
        {
            if (_config?.modules == null) return;
            var modules = WithDependencies(_config.modules, _installed.Keys);
            var toAdd = _config.modules.Where(m => modules.Contains(m.package)).Select(Identifier).ToList();

            _status = Tr.F("Aligning {0} package(s)…", toAdd.Count);
            _modifyRequest = Client.AddAndRemove(toAdd.ToArray(), new string[0]);
        }

        // ── Apply ───────────────────────────────────────────────────────────

        private void Apply()
        {
            var plan = InstallPlan.Build(_config.modules, Ticked(), _installedRefs, _source, _config.basePath);
            if (plan.Add.Count == 0 && plan.Remove.Count == 0)
            {
                _status = Tr.T("Nothing to change.");
                return;
            }

            _status = Tr.F("Applying  (+{0} / -{1})…", plan.Add.Count, plan.Remove.Count);
            _modifyRequest = Client.AddAndRemove(plan.Add.ToArray(), plan.Remove.ToArray());
        }

        private string Identifier(ModuleEntry m) => InstallPlan.Identifier(m, _source, _config.basePath);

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
    }
}
