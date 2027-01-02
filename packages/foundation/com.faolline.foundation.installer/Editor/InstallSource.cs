using System;
using System.Linq;

namespace Faolline.Installer
{
    /// <summary>Where the packages are added from: the repository and the ref of the installer itself.</summary>
    internal sealed class InstallSource
    {
        public InstallSource(string repository, string gitRef)
        {
            Repository = repository;
            Ref = gitRef;
        }

        public string Repository { get; }

        /// <summary>A tag, a branch or a commit.</summary>
        public string Ref { get; }

        /// <summary>Reads the source of a package added by git URL, from its <c>name@url?path=…#ref</c> id.
        /// Without a ref in the url, <paramref name="commit"/> is used, so that every package comes from the same state
        /// of the repository.</summary>
        public static InstallSource FromPackageId(string packageId, string commit)
        {
            var url = packageId.Substring(packageId.IndexOf('@') + 1);
            var gitRef = commit;
            var hash = url.IndexOf('#');
            if (hash >= 0)
            {
                gitRef = url.Substring(hash + 1);
                url = url.Substring(0, hash);
            }

            var query = url.IndexOf('?');
            return new InstallSource(query < 0 ? url : url.Substring(0, query), gitRef);
        }

        /// <summary>The name to show for an installed package's ref when it is not this one; null when it is, or when
        /// the package does not come from git. A commit is cut to its first characters.</summary>
        public string OtherRef(string installedRef)
        {
            if (installedRef == null || installedRef == Ref) return null;
            var isCommit = installedRef.Length == 40 && installedRef.All(Uri.IsHexDigit);
            return isCommit ? installedRef.Substring(0, 7) : installedRef;
        }

        /// <summary>The git URL of one package of the repository.</summary>
        public string Url(string basePath, string folder, string package)
            => $"{Repository}?path={basePath}/{folder}/{package}#{Ref}";
    }
}
