using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// What an audit looks at: what goes into the build. Scenes are opened as previews, so the ones being edited are
    /// never touched; dispose it to close them.
    /// </summary>
    public sealed class AuditContext : IDisposable
    {
        private readonly List<Scene> _previews = new List<Scene>();
        private List<(string, GameObject)> _hierarchies;

        /// <summary>What people decided, set when an audit runs.</summary>
        public AuditRecord Record { get; internal set; }

        /// <summary>The assets looked at.</summary>
        public IReadOnlyList<string> AssetPaths { get; }

        /// <summary>Looks at <paramref name="roots"/> (assets or folders) and what they use.</summary>
        public AuditContext(IEnumerable<string> roots)
        {
            var assets = new List<string>();
            foreach (var root in roots)
            {
                if (AssetDatabase.IsValidFolder(root))
                    assets.AddRange(AssetDatabase.FindAssets(string.Empty, new[] { root }).Select(AssetDatabase.GUIDToAssetPath));
                else assets.Add(root);
            }
            var files = assets.Where(p => !string.IsNullOrEmpty(p) && !AssetDatabase.IsValidFolder(p)).Distinct().ToArray();
            AssetPaths = AssetDatabase.GetDependencies(files, true).Union(files).OrderBy(p => p, StringComparer.Ordinal).ToList();
        }

        /// <summary>Enabled scenes, resources, preloaded and addressable assets.</summary>
        public static IEnumerable<string> BuildRoots()
        {
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled) yield return scene.path;
            foreach (var asset in PlayerSettings.GetPreloadedAssets())
                if (asset != null) yield return AssetDatabase.GetAssetPath(asset);
            foreach (var path in AssetDatabase.GetAllAssetPaths())
                if (path.Contains("/Resources/") && !path.Contains("/Editor/")) yield return path;
            foreach (var path in Addressables()) yield return path;
        }

        // Read by reflection: the package is not required.
        private static IEnumerable<string> Addressables()
        {
            var type = Type.GetType("UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject, Unity.Addressables.Editor");
            var settings = type?.GetProperty("Settings", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (!(settings?.GetType().GetProperty("groups")?.GetValue(settings) is IEnumerable groups)) yield break;
            foreach (var group in groups)
            {
                if (!(group?.GetType().GetProperty("entries")?.GetValue(group) is IEnumerable entries)) continue;
                foreach (var entry in entries)
                    if (entry.GetType().GetProperty("AssetPath")?.GetValue(entry) is string path) yield return path;
            }
        }

        /// <summary>The assets of type <typeparamref name="T"/> looked at.</summary>
        public IEnumerable<(string path, T asset)> Assets<T>() where T : Object
        {
            foreach (var path in AssetPaths)
            {
                var type = AssetDatabase.GetMainAssetTypeAtPath(path);
                if (type != null && typeof(T).IsAssignableFrom(type))
                    yield return (path, AssetDatabase.LoadAssetAtPath<T>(path));
            }
        }

        /// <summary>The root objects of the prefabs and scenes looked at.</summary>
        public IReadOnlyList<(string path, GameObject root)> Hierarchies
        {
            get
            {
                if (_hierarchies != null) return _hierarchies;
                _hierarchies = new List<(string, GameObject)>();
                foreach (var path in AssetPaths)
                {
                    if (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    {
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (prefab != null) _hierarchies.Add((path, prefab));
                    }
                    else if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    {
                        var scene = EditorSceneManager.OpenPreviewScene(path);
                        _previews.Add(scene);
                        _hierarchies.AddRange(scene.GetRootGameObjects().Select(root => (path, root)));
                    }
                }
                return _hierarchies;
            }
        }

        /// <summary>
        /// The components of type <typeparamref name="T"/> of the hierarchies. In a scene, those a prefab looked at
        /// already holds are left to the prefab.
        /// </summary>
        public IEnumerable<(string path, T component)> Components<T>() where T : Component
        {
            var looked = new HashSet<string>(AssetPaths);
            foreach (var (path, root) in Hierarchies)
            foreach (var component in root.GetComponentsInChildren<T>(true))
            {
                if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                    && PrefabUtility.IsPartOfPrefabInstance(component)
                    && looked.Contains(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(component))) continue;
                yield return (path, component);
            }
        }

        /// <summary>The names from the root to <paramref name="transform"/>, telling twins apart.</summary>
        public static string PlaceOf(Transform transform)
        {
            var place = transform.name;
            for (var t = transform; t.parent != null; t = t.parent)
            {
                int twin = 0;
                for (int i = 0; i < t.GetSiblingIndex(); i++)
                    if (t.parent.GetChild(i).name == t.name) twin++;
                if (twin > 0 && t == transform) place += $"#{twin}";
                place = t.parent.name + "/" + place;
            }
            return place;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var scene in _previews) EditorSceneManager.ClosePreviewScene(scene);
            _previews.Clear();
            _hierarchies = null;
        }
    }
}
