using System.Collections.Generic;

namespace Faolline.Installer
{
    /// <summary>What to add to and remove from the project for it to hold the wanted modules.</summary>
    internal sealed class InstallPlan
    {
        /// <summary>Identifiers to add: git URLs, or <c>name@version</c> for registry packages.</summary>
        public List<string> Add { get; } = new List<string>();

        /// <summary>Names of the packages to remove.</summary>
        public List<string> Remove { get; } = new List<string>();

        /// <param name="modules">Every module the window offers.</param>
        /// <param name="wanted">The ticked ones; what they depend on is added to them.</param>
        /// <param name="installed">Installed packages, by name. They are not touched, whatever ref they are at.</param>
        /// <param name="source">Where the packages are added from.</param>
        /// <param name="basePath">Folder of the packages in the repository.</param>
        public static InstallPlan Build(IReadOnlyCollection<FaollineToolsWindow.ModuleEntry> modules, IEnumerable<string> wanted,
            IReadOnlyDictionary<string, string> installed, InstallSource source, string basePath)
        {
            var plan = new InstallPlan();
            var all = FaollineToolsWindow.WithDependencies(modules, wanted);
            foreach (var module in modules)
            {
                var have = installed.ContainsKey(module.package);
                if (!all.Contains(module.package))
                {
                    if (have) plan.Remove.Add(module.package);
                }
                else if (!have)
                {
                    plan.Add.Add(Identifier(module, source, basePath));
                }
            }

            return plan;
        }

        /// <summary>The identifier the Package Manager adds a module with.</summary>
        public static string Identifier(FaollineToolsWindow.ModuleEntry module, InstallSource source, string basePath)
            => module.registry
                ? $"{module.package}@{module.version}"
                : source.Url(basePath, module.folder, module.package);
    }
}
