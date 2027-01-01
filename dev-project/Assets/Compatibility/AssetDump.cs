using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Faolline.Compatibility
{
    /// <summary>
    /// Writes every serialized value of a folder of assets as text. Only short class names are written: a package,
    /// namespace or assembly may be renamed without changing the text, a lost value or type may not.
    /// </summary>
    public static class AssetDump
    {
        // Bookkeeping of the object itself; the last two spell out script and assembly names.
        private static readonly HashSet<string> Skipped = new HashSet<string>
        {
            "m_ObjectHideFlags", "m_CorrespondingSourceObject", "m_PrefabInstance", "m_PrefabAsset",
            "m_GameObject", "m_Script", "m_EditorClassIdentifier"
        };

        public static bool IsOurs(Object target)
            => target != null && target.GetType().Assembly.GetName().Name is var name
               && (name.StartsWith("com.faolline.") || name.StartsWith("SaveSystem"));

        public static string Folder(string folder, List<string> problems)
        {
            var text = new StringBuilder();
            var paths = Directory.GetFiles(folder).Select(p => p.Replace('\\', '/'))
                .Where(p => p.EndsWith(".asset") || p.EndsWith(".prefab"))
                .OrderBy(p => Path.GetFileName(p), System.StringComparer.Ordinal);
            foreach (var path in paths)
                foreach (var target in Targets(path, problems))
                    Append(text, Path.GetFileName(path), target);
            return text.ToString();
        }

        private static IEnumerable<Object> Targets(string path, List<string> problems)
        {
            if (path.EndsWith(".prefab"))
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root == null) { problems.Add(path + ": does not load"); yield break; }
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) > 0)
                    problems.Add(path + ": a component lost its script");
                foreach (var component in root.GetComponents<MonoBehaviour>().Where(IsOurs))
                    yield return component;
                yield break;
            }

            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null) { problems.Add(path + ": does not load"); yield break; }
            if (SerializationUtility.HasManagedReferencesWithMissingTypes(asset))
                problems.Add(path + ": a node, edge or choice lost its class");
            yield return asset;
        }

        private static void Append(StringBuilder text, string file, Object target)
        {
            text.Append("== ").Append(file).Append(" : ").Append(target.GetType().Name).Append('\n');
            var property = new SerializedObject(target).GetIterator();
            var enter = true;
            while (property.Next(enter))
            {
                enter = false;
                if (Skipped.Contains(property.propertyPath)) continue;
                var value = Value(property, out enter);
                if (value != null) text.Append(property.propertyPath).Append(" = ").Append(value).Append('\n');
            }
        }

        private static string Value(SerializedProperty p, out bool enter)
        {
            enter = false;
            var c = CultureInfo.InvariantCulture;
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.ArraySize:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.Character: return p.longValue.ToString(c);
                case SerializedPropertyType.Boolean: return p.boolValue ? "true" : "false";
                case SerializedPropertyType.Float: return p.doubleValue.ToString("R", c);
                case SerializedPropertyType.String: return p.stringValue.Replace("\n", "\\n");
                case SerializedPropertyType.Enum: return p.intValue.ToString(c);
                case SerializedPropertyType.Color: return p.colorValue.ToString("F3", c);
                case SerializedPropertyType.Vector2: return p.vector2Value.ToString("F3", c);
                case SerializedPropertyType.Vector3: return p.vector3Value.ToString("F3", c);
                case SerializedPropertyType.Vector4: return p.vector4Value.ToString("F3", c);
                case SerializedPropertyType.Rect: return p.rectValue.ToString("F3", c);
                case SerializedPropertyType.Bounds: return p.boundsValue.ToString("F3", c);
                case SerializedPropertyType.ObjectReference:
                    var target = p.objectReferenceValue;
                    return target == null ? "none" : target.name + " : " + target.GetType().Name;
                case SerializedPropertyType.ManagedReference:
                    enter = true;
                    var type = p.managedReferenceFullTypename;
                    return string.IsNullOrEmpty(type) ? "none" : type.Substring(type.LastIndexOfAny(new[] { '.', ' ', '/' }) + 1);
                default:
                    enter = p.hasChildren;
                    return p.hasChildren ? null : "(" + p.propertyType + ")";
            }
        }
    }
}
