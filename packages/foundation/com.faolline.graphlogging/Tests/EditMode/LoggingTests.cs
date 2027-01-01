using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.GraphLogging.Tests
{
    /// <summary>
    /// The facade's output: lib prefix, Report always shown, Warning / Error, WarningOnce. (Info gating is the
    /// settings' logic: GraphLoggingSettingsTests.) "Some.Category" is the category these tests always used, so
    /// they add nothing new to the project's settings asset.
    /// </summary>
    public class LoggingTests
    {
        [TearDown]
        public void TearDown() => Logging.ResetWarningsOnce();

        [Test]
        public void Report_AlwaysLogs_WithTheLibPrefix()
        {
            LogAssert.Expect(LogType.Log, "[Some] hello");
            Logging.Report("Some.Category", "hello");
        }

        [Test]
        public void Warning_LogsWithTheLibPrefix()
        {
            LogAssert.Expect(LogType.Warning, "[Some] careful");
            Logging.Warning("Some.Category", "careful");
        }

        [Test]
        public void Error_AlwaysLogs()
        {
            LogAssert.Expect(LogType.Error, "[Some] broken");
            Logging.Error("Some.Category", "broken");
        }

        [Test]
        public void WarningOnce_PrintsOncePerKey()
        {
            LogAssert.Expect(LogType.Warning, "[Some] missing 'hp'");
            Assert.IsTrue(Logging.WarningOnce("Some.Category", "hp", "missing 'hp'"));
            Assert.IsFalse(Logging.WarningOnce("Some.Category", "hp", "missing 'hp'"), "the same key stays quiet");
            LogAssert.NoUnexpectedReceived();

            LogAssert.Expect(LogType.Warning, "[Some] missing 'mp'");
            Assert.IsTrue(Logging.WarningOnce("Some.Category", "mp", "missing 'mp'"), "another key warns");
        }

        [TestCase("GraphCore.Runtime", "Null action skipped.", "[GraphCore] Null action skipped.")]
        [TestCase("GraphCore.Context", "[GraphCore] Local context discarded.", "[GraphCore] Local context discarded.")]
        [TestCase("GraphSave", "Slot unreadable.", "[GraphSave] Slot unreadable.")]
        [TestCase("", "No category.", "No category.")]
        public void Format_PrefixesTheLibOnce(string category, string message, string expected)
            => Assert.AreEqual(expected, Logging.Format(category, message));
    }
}
