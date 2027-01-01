using System.IO;
using System.Linq;
using UnityEditor.PackageManager;

namespace Faolline.Graph.Import.Tests
{
    /// <summary>
    /// Resolves a path inside this package, wherever the Package Manager put it: the dev project
    /// references the folder, a consumer gets a copy under Library/PackageCache.
    /// </summary>
    static class PackageRoot
    {
        public static string Combine(params string[] relativeSegments)
        {
            var basePath = PackageInfo.FindForAssembly(typeof(PackageRoot).Assembly).resolvedPath;

            return Path.Combine(new[] { basePath }.Concat(relativeSegments).ToArray());
        }
    }
}
