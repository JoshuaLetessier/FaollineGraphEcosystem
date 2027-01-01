using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.GraphLocalization.Tests
{
    public class LocalizationWarningsTests
    {
        [TearDown]
        public void TearDown() => LocalizationWarnings.Reset();

        [Test]
        public void Once_PrintsOncePerKey()
        {
            LogAssert.Expect(LogType.Warning, "[GraphLocalization] missing 'hp'");
            Assert.IsTrue(LocalizationWarnings.Once("hp", "[GraphLocalization] missing 'hp'"));
            Assert.IsFalse(LocalizationWarnings.Once("hp", "[GraphLocalization] missing 'hp'"), "the same key stays quiet");
            LogAssert.NoUnexpectedReceived();

            LogAssert.Expect(LogType.Warning, "[GraphLocalization] missing 'mp'");
            Assert.IsTrue(LocalizationWarnings.Once("mp", "[GraphLocalization] missing 'mp'"), "another key warns");
        }

        [Test]
        public void Reset_MakesEachKeyWarnAgain()
        {
            LogAssert.Expect(LogType.Warning, "[GraphLocalization] again");
            LocalizationWarnings.Once("again", "[GraphLocalization] again");
            LocalizationWarnings.Reset();
            LogAssert.Expect(LogType.Warning, "[GraphLocalization] again");
            Assert.IsTrue(LocalizationWarnings.Once("again", "[GraphLocalization] again"));
        }
    }
}
