using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Faolline.GraphCore;

namespace Faolline.GraphStandard.Tests
{
    /// <summary>Scalar conditions read an absent key as false SILENTLY by default; WarnOnMissing opts into a warning
    /// (consistent with the collection conditions, which are already silent on absence).</summary>
    public class ConditionWarnOnMissingTests
    {
        [Test]
        public void TwoConditions_WithTheSameName_OnTheSameMissingVariable_EachWarn()
        {
            var missing = VariableDef.Int("shared_missing");
            var first = ScriptableObject.CreateInstance<IntCondition>();
            var second = ScriptableObject.CreateInstance<IntCondition>();
            first.Variable = second.Variable = missing;
            first.WarnOnMissing = second.WarnOnMissing = true;
            try
            {
                LogAssert.Expect(LogType.Warning, new Regex("IntCondition.*not found"));
                Assert.IsFalse(first.Evaluate(new BaseContext()));
                LogAssert.Expect(LogType.Warning, new Regex("IntCondition.*not found"));
                Assert.IsFalse(second.Evaluate(new BaseContext()));
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); Object.DestroyImmediate(missing); }
        }

        [Test]
        public void BoolCondition_AbsentKey_IsFalse_Silently_ByDefault()
        {
            var missing = VariableDef.Bool("missing");
            var c = ScriptableObject.CreateInstance<BoolCondition>();
            c.Variable = missing; c.ExpectedValue = true;
            try { Assert.IsFalse(c.Evaluate(new BaseContext())); }   // no warning by default
            finally { Object.DestroyImmediate(c); Object.DestroyImmediate(missing); }
        }

        [Test]
        public void BoolCondition_AbsentKey_Warns_WhenOptedIn()
        {
            var missing = VariableDef.Bool("missing");
            var c = ScriptableObject.CreateInstance<BoolCondition>();
            c.Variable = missing; c.ExpectedValue = true; c.WarnOnMissing = true;
            try
            {
                LogAssert.Expect(LogType.Warning, new Regex("BoolCondition.*not found"));
                Assert.IsFalse(c.Evaluate(new BaseContext()));
            }
            finally { Object.DestroyImmediate(c); Object.DestroyImmediate(missing); }
        }

        [Test]
        public void IntCondition_AbsentKey_IsFalse_Silently_ByDefault()
        {
            var missing = VariableDef.Int("missing");
            var c = ScriptableObject.CreateInstance<IntCondition>();
            c.Variable = missing; c.ExpectedValue = 1;
            try { Assert.IsFalse(c.Evaluate(new BaseContext())); }
            finally { Object.DestroyImmediate(c); Object.DestroyImmediate(missing); }
        }
    }
}
