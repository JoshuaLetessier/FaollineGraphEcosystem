using NUnit.Framework;

namespace Faolline.Installer.Tests
{
    public class InstallSourceTests
    {
        private const string Repo = "https://example.com/tools.git";
        private const string Id = "com.faolline.foundation.installer@" + Repo + "?path=/packages/foundation/x";

        [Test]
        public void TheRefIsTheOneTheInstallerWasAddedWith()
        {
            var source = InstallSource.FromPackageId(Id + "#v2.0.0", "abc123");

            Assert.AreEqual(Repo, source.Repository);
            Assert.AreEqual("v2.0.0", source.Ref);
            Assert.AreEqual(Repo + "?path=/packages/graph/com.faolline.graph.core#v2.0.0",
                source.Url("/packages", "graph", "com.faolline.graph.core"));
        }

        [Test]
        public void WithoutARef_TheCommitIsPinned()
            => Assert.AreEqual("abc123", InstallSource.FromPackageId(Id, "abc123").Ref);

        [TestCase("v2", null)]
        [TestCase(null, null)]
        [TestCase("my-fix", "my-fix")]
        [TestCase("0123456789abcdef0123456789abcdef01234567", "0123456")]
        public void ARefThatIsNotTheInstallers_IsNamed_ACommitByItsFirstCharacters(string installed, string expected)
            => Assert.AreEqual(expected, new InstallSource("repo.git", "v2").OtherRef(installed));

        [Test]
        public void AnSshAddress_KeepsItsUserName()
            => Assert.AreEqual("git@example.com:me/tools.git",
                InstallSource.FromPackageId("a@git@example.com:me/tools.git?path=/x#v1", "h").Repository);
    }
}
