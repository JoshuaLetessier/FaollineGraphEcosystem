using Faolline.GraphCore.Editor;
using NUnit.Framework;

namespace Faolline.GraphCore.Tests
{
    public class GraphEcosystemModuleSelectorTests
    {
        [Test]
        public void OnlyTheGivenModules_AndWhatTheyNeed_AreIncluded()
        {
            GraphEcosystemModuleSelector.ModuleEntry Module(string package, params string[] dependsOn)
                => new GraphEcosystemModuleSelector.ModuleEntry { package = package, dependsOn = dependsOn };
            var modules = new[]
            {
                Module("logging"),
                Module("core", "logging"),
                Module("localization", "logging"),
                Module("unity-localization", "localization"),
                Module("dialogue", "core", "localization"),
            };

            CollectionAssert.AreEquivalent(new[] { "dialogue", "core", "localization", "logging" },
                GraphEcosystemModuleSelector.WithDependencies(modules, new[] { "dialogue", "com.unity.ugui" }));
        }
    }
}
