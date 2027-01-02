using System.Linq;
using NUnit.Framework;

namespace Faolline.Installer.Tests
{
    public class FaollineToolsWindowTests
    {
        [Test]
        public void Modules_AreGroupedByCategory_InTheCategoriesOrder_KeepingTheirOwn()
        {
            FaollineToolsWindow.ModuleEntry Module(string package, string category)
                => new FaollineToolsWindow.ModuleEntry { package = package, category = category };
            var modules = new[]
            {
                Module("save", "Save"), Module("core", "Graph"), Module("new-one", "Unheard of"),
                Module("editor", "Common"), Module("quest", "Graph"),
            };

            var groups = FaollineToolsWindow.ByCategory(modules);

            CollectionAssert.AreEqual(new[] { "Common", "Graph", "Save", "Unheard of" }, groups.Select(g => g.Key));
            CollectionAssert.AreEqual(new[] { "core", "quest" }, groups.ElementAt(1).Select(m => m.package));
        }

        [Test]
        public void OnlyTheGivenModules_AndWhatTheyNeed_AreIncluded()
        {
            FaollineToolsWindow.ModuleEntry Module(string package, params string[] dependsOn)
                => new FaollineToolsWindow.ModuleEntry { package = package, dependsOn = dependsOn };
            var modules = new[]
            {
                Module("logging"),
                Module("core", "logging"),
                Module("localization", "logging"),
                Module("unity-localization", "localization"),
                Module("dialogue", "core", "localization"),
            };

            CollectionAssert.AreEquivalent(new[] { "dialogue", "core", "localization", "logging" },
                FaollineToolsWindow.WithDependencies(modules, new[] { "dialogue", "com.unity.ugui" }));
        }
    }
}
