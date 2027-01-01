using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.GraphCore.Tests
{
    public class GraphWarningsTests
    {
        [TearDown]
        public void TearDown() => GraphWarnings.Reset();

        [Test]
        public void Once_PrintsOncePerKey()
        {
            LogAssert.Expect(LogType.Warning, "[GraphCore] missing 'hp'");
            Assert.IsTrue(GraphWarnings.Once("hp", "[GraphCore] missing 'hp'"));
            Assert.IsFalse(GraphWarnings.Once("hp", "[GraphCore] missing 'hp'"), "the same key stays quiet");
            LogAssert.NoUnexpectedReceived();

            LogAssert.Expect(LogType.Warning, "[GraphCore] missing 'mp'");
            Assert.IsTrue(GraphWarnings.Once("mp", "[GraphCore] missing 'mp'"), "another key warns");
        }

        [Test]
        public void Reset_MakesEachKeyWarnAgain()
        {
            LogAssert.Expect(LogType.Warning, "[GraphCore] again");
            GraphWarnings.Once("again", "[GraphCore] again");
            GraphWarnings.Reset();
            LogAssert.Expect(LogType.Warning, "[GraphCore] again");
            Assert.IsTrue(GraphWarnings.Once("again", "[GraphCore] again"));
        }
    }
}
