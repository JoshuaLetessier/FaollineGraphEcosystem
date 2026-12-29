using UnityEditor;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Gives every category asset its own id, a copied one included.</summary>
    internal sealed class VolumeCategoryIdentity : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
            {
                if (!path.EndsWith(".asset") || AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(VolumeCategory)) continue;
                var category = AssetDatabase.LoadAssetAtPath<VolumeCategory>(path);
                if (category == null || !category.Claim(AssetDatabase.AssetPathToGUID(path))) continue;
                EditorUtility.SetDirty(category);
                // Not during the import that raised this.
                EditorApplication.delayCall += () => AssetDatabase.SaveAssetIfDirty(category);
            }
        }
    }
}
