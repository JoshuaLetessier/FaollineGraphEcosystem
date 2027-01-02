using System.Collections.Generic;
using NUnit.Framework;

namespace Faolline.Installer.Tests
{
    public class InstallPlanTests
    {
        private static readonly InstallSource Source = new InstallSource("repo.git", "v2");

        private static FaollineToolsWindow.ModuleEntry Module(string package, params string[] dependsOn)
            => new FaollineToolsWindow.ModuleEntry { package = package, folder = "f", dependsOn = dependsOn };

        private static readonly FaollineToolsWindow.ModuleEntry[] Modules =
        {
            Module("editor"), Module("core", "editor"), Module("dialogue", "core"), Module("save"),
            new FaollineToolsWindow.ModuleEntry { package = "registry-one", version = "1.0.0", registry = true },
        };

        private static InstallPlan Plan(string[] wanted, Dictionary<string, string> installed)
            => InstallPlan.Build(Modules, wanted, installed, Source, "/p");

        [Test]
        public void AChosenPackage_ComesWithAllItsDependencies_AtTheInstallersRef()
        {
            var plan = Plan(new[] { "dialogue" }, new Dictionary<string, string>());

            CollectionAssert.AreEquivalent(new[]
            {
                "repo.git?path=/p/f/editor#v2", "repo.git?path=/p/f/core#v2", "repo.git?path=/p/f/dialogue#v2",
            }, plan.Add);
            CollectionAssert.IsEmpty(plan.Remove);
        }

        [Test]
        public void InstallingOneTool_AddsNothingItDoesNotNeed()
            => CollectionAssert.AreEqual(new[] { "repo.git?path=/p/f/save#v2" },
                Plan(new[] { "save" }, new Dictionary<string, string>()).Add);

        [Test]
        public void AnInstalledPackage_IsLeftAtItsRef_EvenWhenAnotherOneIsAdded()
        {
            var plan = Plan(new[] { "core", "editor", "save" },
                new Dictionary<string, string> { ["core"] = "my-fix", ["editor"] = "v2" });

            CollectionAssert.AreEqual(new[] { "repo.git?path=/p/f/save#v2" }, plan.Add);
        }

        [Test]
        public void AnUntickedPackage_IsRemoved_UnlessAnotherNeedsIt()
        {
            var plan = Plan(new[] { "dialogue" }, new Dictionary<string, string>
            {
                ["editor"] = "v2", ["core"] = "v2", ["dialogue"] = "v2", ["save"] = "v2",
            });

            CollectionAssert.AreEqual(new[] { "save" }, plan.Remove);
            CollectionAssert.IsEmpty(plan.Add);
        }

        [Test]
        public void ARegistryPackage_IsAddedByNameAndVersion()
            => CollectionAssert.AreEqual(new[] { "registry-one@1.0.0" },
                Plan(new[] { "registry-one" }, new Dictionary<string, string>()).Add);
    }
}
