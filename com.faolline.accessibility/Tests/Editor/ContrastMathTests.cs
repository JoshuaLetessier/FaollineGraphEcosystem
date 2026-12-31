using Faolline.Accessibility.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Faolline.Accessibility.Tests
{
    public class ContrastMathTests
    {
        [Test]
        public void TheRatio_IsTheOneOfTheStandard()
        {
            Assert.AreEqual(21f, ContrastRatio.Of(Color.black, Color.white), 0.01f);
            Assert.AreEqual(4.54f, ContrastRatio.Of(new Color32(118, 118, 118, 255), Color.white), 0.01f);
        }

        [Test]
        public void WithNothingBehind_WhiteText_CanBeAnything()
        {
            var (worst, best) = new ContrastBackdrop().Against(Color.white);

            Assert.AreEqual(1f, worst);
            Assert.AreEqual(21f, best, 0.01f);
        }

        [Test]
        public void ADarkEnoughPanel_SettlesIt_WhateverIsBehind()
        {
            var backdrop = new ContrastBackdrop();
            backdrop.Add(new Color(0f, 0f, 0f, 0.75f));

            Assert.GreaterOrEqual(backdrop.Against(Color.white).worst, 4.5f);
            Assert.Less(backdrop.Against(new Color(0.15f, 0.15f, 0.15f)).best, 4.5f);
        }

        [Test]
        public void AnImage_ForgetsWhatWasUnderIt()
        {
            var backdrop = new ContrastBackdrop();
            backdrop.Add(Color.black);
            backdrop.Unknown();

            Assert.AreEqual(1f, backdrop.Against(Color.white).worst);
        }

        [Test]
        public void ASeeThroughText_IsBlendedWithWhatIsUnderIt()
        {
            var backdrop = new ContrastBackdrop();
            backdrop.Add(Color.black);

            var faint = backdrop.Against(new Color(1f, 1f, 1f, 0.3f));

            Assert.Less(faint.best, 4.5f);
        }
    }
}
