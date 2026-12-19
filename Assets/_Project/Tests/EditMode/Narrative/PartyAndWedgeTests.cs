using Eclipse.Narrative;
using Eclipse.Narrative.Coop;
using NUnit.Framework;

namespace Eclipse.Tests.Narrative
{
    public class PartyAndWedgeTests
    {
        [TearDown]
        public void TearDown()
        {
            Party.CountProvider = null;
        }

        [Test]
        public void Count_IsOne_WhenCountProviderIsNull()
        {
            Party.CountProvider = null;
            Assert.AreEqual(1, Party.Count, "Party.Count is 1 when CountProvider is null.");
        }

        [TestCase(0, 1)]
        [TestCase(-1, 1)]
        [TestCase(-8, 1)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(5, 5)]
        public void Count_IsOneForNonPositive_OtherwiseEqualsProvider(int provided, int expected)
        {
            Party.CountProvider = () => provided;
            Assert.AreEqual(expected, Party.Count, "Party.Count is 1 when the provider returns 0 or less, otherwise the provider value.");
        }

        [TestCase(1, 2)]
        [TestCase(2, 1)]
        [TestCase(3, 0)]
        [TestCase(10, 0)]
        public void AllowedWedges_ScalesWithPartyCount(int partyCount, int expected)
        {
            Party.CountProvider = () => partyCount;
            Assert.AreEqual(expected, CoopFuse.AllowedWedges, "AllowedWedges is 2, 1, then 0 as party size grows from 1.");
        }
    }
}