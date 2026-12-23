using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-ui-layout-v2.md §10.1 ShellChipTextTests.
    public class ShellChipTextTests
    {
        [Test]
        public void ChipLabel_PositivePercent()
        {
            Assert.AreEqual("+30% REACH", ShellChipText.ChipLabel(30));
        }

        [Test]
        public void ChipLabel_NegativePercent()
        {
            Assert.AreEqual("-20% REACH", ShellChipText.ChipLabel(-20));
        }

        [Test]
        public void ChipLabel_Zero_IsEmpty()
        {
            Assert.AreEqual("", ShellChipText.ChipLabel(0));
        }

        [Test]
        public void TooltipBody_PositivePercent()
        {
            Assert.AreEqual("Your next post reaches 30% more people.", ShellChipText.TooltipBody(30));
        }

        [Test]
        public void TooltipBody_NegativePercent()
        {
            Assert.AreEqual("Your next post reaches 20% fewer people.", ShellChipText.TooltipBody(-20));
        }

        [Test]
        public void TooltipBody_Zero_IsEmpty()
        {
            Assert.AreEqual("", ShellChipText.TooltipBody(0));
        }

        [Test]
        public void DayLabel_WorkedValues()
        {
            Assert.AreEqual("DAY 3/14", ShellChipText.DayLabel(3, 14));
            Assert.AreEqual("DAY 0/14", ShellChipText.DayLabel(0, 14));
            Assert.AreEqual("DAY 14/14", ShellChipText.DayLabel(14, 14));
        }

        // SPEC-economy-time.md §3.3: HintLabel_IsConstantCopy retired -- the low-energy
        // hint arm (ShellChipText.HintLabel/HintLabelText) is deleted; chip priority is
        // now burnout > reach.
    }
}
