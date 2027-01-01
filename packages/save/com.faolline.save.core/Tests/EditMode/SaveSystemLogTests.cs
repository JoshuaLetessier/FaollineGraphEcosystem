using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.Save.Tests
{
    [TestFixture]
    public class SaveSystemLogTests
    {
        [TearDown]
        public void TearDown()
        {
            SaveSystemLog.Verbose = true; // restore default so other tests aren't affected
        }

        [Test]
        public void Info_LogsWhenVerboseTrue()
        {
            SaveSystemLog.Verbose = true;

            LogAssert.Expect(LogType.Log, "unittest info message");
            SaveSystemLog.Info("unittest info message");
        }

        [Test]
        public void Info_DoesNotLogWhenVerboseFalse()
        {
            SaveSystemLog.Verbose = false;

            bool received = false;
            void Handler(string condition, string stackTrace, LogType type) => received = true;

            Application.logMessageReceived += Handler;
            SaveSystemLog.Info("unittest info message that should be silenced");
            Application.logMessageReceived -= Handler;

            Assert.IsFalse(received);
        }

        [Test]
        public void Error_AlwaysLogs_RegardlessOfVerboseFlag()
        {
            SaveSystemLog.Verbose = false;

            LogAssert.Expect(LogType.Error, "unittest error message");
            SaveSystemLog.Error("unittest error message");
        }
    }
}
