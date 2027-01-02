using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Faolline.Installer.Tests
{
    /// <summary>The list the window offers, against the package.json files beside the installer.</summary>
    public class ModuleListTests
    {
        [Serializable]
        private class Config
        {
            public FaollineToolsWindow.ModuleEntry[] modules;
        }

        private static string Installer => PackageInfo.FindForAssembly(typeof(FaollineToolsWindow).Assembly).resolvedPath;

        private static FaollineToolsWindow.ModuleEntry[] Listed
            => JsonUtility.FromJson<Config>(File.ReadAllText(Path.Combine(Installer, "Editor", "FaollineModules.json"))).modules
                .Where(m => !m.registry).ToArray();

        private static string Manifest(string domain, string package)
            => File.ReadAllText(Path.Combine(Installer, "..", "..", domain, package, "package.json"));

        private static IEnumerable<string> FaollineDependencies(string manifest)
        {
            var block = System.Text.RegularExpressions.Regex.Match(manifest, "\"dependencies\"\\s*:\\s*\\{([^}]*)\\}").Groups[1].Value;
            return System.Text.RegularExpressions.Regex.Matches(block, "\"(com\\.faolline\\.[\\w.]+)\"")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value);
        }

        [Test]
        public void EveryPackage_ButTheInstallerAndTheSamples_IsListed()
        {
            var root = Path.Combine(Installer, "..", "..");
            var packages = Directory.GetDirectories(root)
                .Where(domain => Path.GetFileName(domain) != "samples")
                .SelectMany(Directory.GetDirectories)
                .Select(Path.GetFileName)
                .Where(name => name != "com.faolline.foundation.installer");

            CollectionAssert.AreEquivalent(packages, Listed.Select(m => m.package));
        }

        [Test]
        public void EveryModule_HasTheVersionAndTheDependenciesOfItsPackage()
        {
            var differences = new List<string>();
            foreach (var module in Listed)
            {
                var manifest = Manifest(module.folder, module.package);
                var version = System.Text.RegularExpressions.Regex.Match(manifest, "\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
                if (version != module.version)
                    differences.Add($"{module.package}: version {module.version}, package.json {version}");

                var declared = FaollineDependencies(manifest).OrderBy(d => d).ToArray();
                var listed = module.dependsOn.OrderBy(d => d).ToArray();
                if (!declared.SequenceEqual(listed))
                    differences.Add($"{module.package}: dependsOn [{string.Join(", ", listed)}], package.json [{string.Join(", ", declared)}]");
            }

            CollectionAssert.IsEmpty(differences);
        }
    }
}
